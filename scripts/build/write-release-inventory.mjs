import { createHash } from 'node:crypto';
import { createReadStream, existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { basename, isAbsolute, join, relative, resolve, sep } from 'node:path';

const [payload, output, offline, version, offlineVersion] = process.argv.slice(2);
const nuget = process.env.NUGET_PACKAGES ?? join(homedir(), '.nuget', 'packages');
const contents = new Map();

const readJson = (path) => JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/u, ''));
const xmlEntities = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'" };
const decodeXml = (value) => value.replace(/&(amp|lt|gt|quot|apos);/gu, (_, entity) => xmlEntities[entity]);
const purl = (ecosystem, name, release) =>
  `pkg:${ecosystem}/${name.split('/').map(encodeURIComponent).join('/')}@${encodeURIComponent(release)}`;

function include(component, files = []) {
  const ref = component.purl ?? `wirevanta:${component.name}@${component.version}`;
  const existing = contents.get(ref);
  if (existing) return existing;
  const entry = { component: { ...component, 'bom-ref': ref }, files };
  contents.set(ref, entry);
  return entry;
}

function licenseFiles(directory, recursive = false) {
  return readdirSync(directory, { withFileTypes: true }).flatMap((item) => {
    const path = join(directory, item.name);
    if (item.isDirectory() && recursive && ['data', 'build', 'legal'].includes(item.name)) {
      return licenseFiles(path, true);
    }
    return item.isFile() && /^(licen[cs]e|notice|copying|third[-_ ]?party|osmf)/iu.test(item.name) ? [path] : [];
  });
}

function includeNuget(name, release) {
  const directory = join(nuget, name.toLowerCase(), release);
  const manifest = readdirSync(directory).find((file) => file.endsWith('.nuspec'));
  if (!manifest) throw new Error(`Missing NuGet manifest for ${name}/${release}`);
  const nuspec = readFileSync(join(directory, manifest), 'utf8');
  const license = /<license\s+type="(expression|file)"[^>]*>([^<]+)<\/license>/u.exec(nuspec);
  const licenseUrl = /<licenseUrl>([^<]+)<\/licenseUrl>/u.exec(nuspec)?.[1];
  const copyright = /<copyright>([^<]+)<\/copyright>/u.exec(nuspec)?.[1];
  const files = licenseFiles(directory, true);
  if (license?.[1] === 'file') {
    const path = resolve(directory, decodeXml(license[2]));
    const member = relative(directory, path);
    if (!member || isAbsolute(member) || member === '..' || member.startsWith(`..${sep}`)) {
      throw new Error(`License path outside package ${name}/${release}`);
    }
    if (!existsSync(path)) throw new Error(`Missing declared license for ${name}/${release}`);
    if (!files.includes(path)) files.push(path);
  }
  const licenses = license?.[1] === 'expression' ? [{ expression: decodeXml(license[2]) }] :
    (license || licenseUrl) ? [{ license: { name: license ? decodeXml(license[2]) : 'Package license terms', ...(licenseUrl ? { url: decodeXml(licenseUrl) } : {}) } }] : [];
  return include({ type: 'library', name, version: release, purl: purl('nuget', name, release),
    ...(licenses.length ? { licenses } : {}), ...(copyright ? { copyright: decodeXml(copyright) } : {}) }, files);
}

const roots = [];
for (const name of ['Desktop', 'Service', 'Uninstall']) {
  const app = include({ type: 'application', name: `WireVanta.${name}`, version });
  app.dependencies = [];
  roots.push(app.component['bom-ref']);
  const deps = readJson(join(payload, name, `WireVanta.${name}.deps.json`));
  const target = deps.targets[deps.runtimeTarget.name];
  for (const [key, library] of Object.entries(deps.libraries)) {
    if (!target[key] || !['package', 'runtimepack'].includes(library.type)) continue;
    const [packageName, release] = key.split('/');
    const dependency = includeNuget(packageName.replace(/^runtimepack\./u, ''), release);
    app.dependencies.push(dependency.component['bom-ref']);
  }
}

const frontend = include({ type: 'application', name: 'WireVanta.UI', version });
frontend.dependencies = [];
roots.push(frontend.component['bom-ref']);
const npm = readJson(join('frontend', 'package-lock.json'));
for (const [path, record] of Object.entries(npm.packages)) {
  if (!path.startsWith('node_modules/') || record.dev || !record.version) continue;
  const directory = join('frontend', path);
  if (!existsSync(directory)) {
    if (record.optional) continue;
    throw new Error(`Missing npm install directory ${path}`);
  }
  const metadata = readJson(join(directory, 'package.json'));
  if (metadata.version !== record.version) throw new Error(`Unexpected npm version at ${path}`);
  const declared = typeof metadata.license === 'string' ? metadata.license : metadata.license?.type;
  const license = declared && { license: { name: declared } };
  const dependency = include({ type: 'library', name: metadata.name, version: record.version,
    purl: purl('npm', metadata.name, record.version), ...(license ? { licenses: [license] } : {}) }, licenseFiles(directory));
  frontend.dependencies.push(dependency.component['bom-ref']);
}

for (const name of ['WixToolset.Sdk', 'WixToolset.Bal.wixext', 'WixToolset.Util.wixext']) {
  roots.push(includeNuget(name, '7.0.1').component['bom-ref']);
}
const webviewHash = createHash('sha256');
for await (const block of createReadStream(offline)) webviewHash.update(block);
const webview = include({ type: 'application', name: 'Microsoft Edge WebView2 Evergreen Standalone x64',
  version: offlineVersion, publisher: 'Microsoft Corporation',
  hashes: [{ alg: 'SHA-256', content: webviewHash.digest('hex') }],
  licenses: [{ license: { name: 'Microsoft Edge WebView2 Runtime distribution terms',
    url: 'https://learn.microsoft.com/microsoft-edge/webview2/concepts/distribution' } }] });
roots.push(webview.component['bom-ref']);

const members = [...contents.entries()].sort(([a], [b]) => a.localeCompare(b, 'en'));
const product = { type: 'application', name: 'WireVanta', version, 'bom-ref': `wirevanta:WireVanta@${version}` };
const distinct = (values) => [...new Set(values)].sort();
const bom = { bomFormat: 'CycloneDX', specVersion: '1.5', version: 1, metadata: { component: product },
  components: members.map(([, entry]) => entry.component),
  dependencies: [{ ref: product['bom-ref'], dependsOn: distinct(roots) },
    ...members.map(([ref, entry]) => ({ ref, dependsOn: distinct(entry.dependencies ?? []) }))] };

const sbom = join(output, 'sbom');
mkdirSync(sbom);
writeFileSync(join(sbom, 'wirevanta.cdx.json'), `${JSON.stringify(bom, null, 2)}\n`);
const notices = ['# Üçüncü taraf bileşen bildirimleri', '',
  'Bu envanter yayımlanan Desktop ve Service çalışma zamanı listelerini, kurulu npm üretim bağımlılıklarını ve kurulum zincirini kapsar. WebView2 sürümü, çevrimdışı taşıyıcı EXE’nin dosya sürümüdür.', ''];
const printed = new Set();
for (const [, { component, files }] of members) {
  notices.push(`## ${component.name} ${component.version}`, '');
  if (component.copyright) notices.push(component.copyright, '');
  for (const item of component.licenses ?? []) notices.push(item.expression ??
    (item.license.url ? `${item.license.name}\n${item.license.url}` : item.license.name), '');
  for (const file of files.sort()) {
    const data = readFileSync(file, 'utf8');
    const hash = createHash('sha256').update(data).digest('hex');
    if (printed.has(hash)) continue;
    printed.add(hash);
    notices.push(`### ${basename(file)}`, '', data, '');
  }
}
writeFileSync(join(output, 'THIRD-PARTY-NOTICES.md'), `${notices.join('\n')}\n`);
