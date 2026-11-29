# Phase 01 — Project Foundation & Governance

**Durum ACCEPTED · 29 Kasım 2026.** Kullanıcı Phase 01 VM denemesini atladı ve sonraki fazları yetkilendirdi. İki self-contained prob yerel doğrulamadan geçti. Gerçek guest ETW ve LocalService Named Pipes SKIPPED.

## 1–5. Faz, özet, kapsam ve görevler

1. **Faz:** Phase 01 — Project Foundation & Governance.
2. **Özet:** Plan ve repository temeli kaydedildi. Hedef SDK ile gerçek build/test ve paket uyumluluk denemeleri yapıldı. Standart kullanıcı pipe smoke, WPF yerel render, sentetik ETW fixture/traffic, WiX MSI/Burn build ve Microsoft payload imzası doğrulandı.
3. **Onaylı kapsam:** WV-P01-T01–T05. Kişisel ve ticari olmayan proje için WiX 7.0.1 OSMF EULA v1.1 ve proje bazlı restore/build izinli. Ana işletim sisteminde servis kaydı, yükseltilmiş sistem işlemi ve global kurulum kullanıcı tarafından kapsam dışı bırakıldı.
4. **Tamamlanan:** WV-P01-T01, WV-P01-T02, WV-P01-T03, WV-P01-T05.
5. **Atlanan:** WV-P01-T04 standart kullanıcı kısmı çalıştırıldı. Gerçek LocalService kimliği ve ETW ölçüm katmanı, byte ve loss doğrulaması kullanıcı kararıyla SKIPPED.

## 6–10. Projeler, dosyalar, mimari ve sürümler

6. **Oluşturulan projeler:** Ürün solution'ında WireVanta.SharedKernel ve WireVanta.SharedKernel.Tests. Solution dışında DotNetCompatibility, FrontendCompatibility, NamedPipeProbe, EtwProbe ve InstallerProbe MSI/Burn.
7. **Oluşturulan dosyalar:** 96 kaynak, belge veya manifest. Tam liste aşağıda. Ayrıca yerel Git metadata, yok sayılan araçlar ve build/test çıktıları oluştu.
8. **Değiştirilen eski dosyalar:** Başlangıçtaki .qodo klasörlerine dokunulmadı. Bu fazda gözden geçirilen ve düzeltilen dosyalar Phase 01 içinde oluşturuldu.
9. **Mimari:** Tek solution ve bağımlılıksız SharedKernel tabanı. Problar ürün solution, publish ve kurulum manifestinin dışında. Generic Host, ürün WPF/React ve üretim collector sonraki onaylı fazlara bağlı.
10. **Sürümler:** Proje dizininde SHA doğrulanmış .NET SDK 10.0.404, Node 24.22.3/npm 11.19.1. Win SDK 10.0.26100.0, mevcut Evergreen 158.0.4370.45, WiX SDK/Bal/Util 7.0.1. Geçişli pin'ler lock dosyalarında. [Tam sürüm matrisi](../../development/dependency-matrix.md).

## 11–18. Uygulama alanları

11. **Backend:** SharedKernel, 64 bit negatif olmayan ByteCount ve dört test. Üretim backend host faz kapsamı dışında.
12. **Frontend:** İzole React/Vite/Tailwind test fixture, TypeScript strict, yerel font ve npm lock. Gerçek ürün ekranları oluşturulmadı.
13. **Desktop:** İzole WPF ve kurulu WebView2 Runtime ile yerel HTML ve DOM okuma. Üretim Desktop projesi sonraki fazda.
14. **IPC:** İzole gRPC/protobuf Check çağrısı. Çalışan test PID’si ve standart kullanıcı kimliği kontrolü. Sıfır TCP soketi ve shutdown sonrası kapalı pipe. LocalService kabulü açık.
15. **Veritabanı:** Geçici in-memory SQLite, EF ekleme/okuma ve runtime motor sürümü 3.53.3 doğrulandı. Üretim DB ya da migration oluşturulmadı.
16. **Güvenlik:** Standart kullanıcı, yalnız loopback sentetik aktarım, ürün dışı örnek veriler. npm audit ve NuGet geçişli görünümü danışılan kaynaklarda açık bildirmedi. Test paketlerinde ürün imzası yok. Microsoft Evergreen Authenticode geçerli. Ajan commit/push/staging işlemi yapmadı.
17. **Localization:** en/de/tr ve native/installer sözleşmesi belgede. Ürün çevirisi, parity ve üç dilli VM kurulum testleri `NOT RUN`.
18. **Tasarım:** Industrial Minimalism, onaylı iki palet, System tema, Inter/IBM Plex Mono ve erişilebilirlik kuralları kaydedildi. Gerçek UI tasarım uyum testi `NOT RUN`.

## 19–22. Komutlar ve doğrulama kanıtı

19. **Komutlar:** `git init`, `git status --short --branch`, `git ls-files --others --exclude-standard`, `scripts/setup/check-prerequisites.ps1`, normal ve `-Locked` restore scripti, Release build ve xUnit/Coverlet scripti. `dotnet format WireVanta.sln --verify-no-changes --no-restore`. İzole csproj'larda `dotnet restore --locked-mode` ve `dotnet build -c Release --no-restore`. `dotnet tool restore`, EF/SBOM/Gitleaks sürüm komutları. `npm install --package-lock-only`, `npm ci`, `npm run typecheck`, `npm run build`, `npm run test:coverage`, `npm audit`. `DotNetCompatibility.exe --webview`, `NamedPipeProbe.exe` temiz ve process URL env'li koşul, `EtwProbe.exe --fixture`, `--workload-only` ve parametresiz. Proje bazlı WiX restore/build, `Get-AuthenticodeSignature`, `signtool verify /pa /v`, SHA-256.
20. **Test sonuçları:**

| Kontrol | Sonuç | Kanıt |
|---|---|---|
| Bootstrap xUnit | PASS | 4 geçti, 0 başarısız, 0 atlanan, backend.trx ve Cobertura |
| Frontend Vitest | PASS | 1 geçti, 0 başarısız, Zustand/Zod ve kullanıcı etkileşimi |
| EF/SQLite, Serilog, FluentValidation, JSON Schema | PASS | Gerçek EF yaz/oku ve SQLite 3.53.3 |
| WPF/WebView2 | PASS | Yerel HTML ve DOM sonucu Evergreen 158.0.4370.45, `Elevated=False` |
| Standard-user Named Pipes | PASS | 3 normal + 3 URL env koşulu, gözlemde sıfır TCP soketi. Her koşulda pipe shutdown testi |
| ETW fixture ve sentetik loopback | PASS | Atıf/Unknown/loss fixture. 3 TCP + 3 UDP aktarımı, TCP 196.608 ve UDP 49.152 payload byte |
| Standart kullanıcı kernel ETW | BLOCKED | Windows `0x80070005`, exit 2, kernel session başlamadı |
| Gerçek LocalService ETW ve gRPC | SKIPPED | Self-contained VM paketi hazır. Kullanıcı denemeyi atladı |
| Self-contained win-x64 problar ve VM ISO | PASS | İki locked restore/publish, paketlenmiş .NET runtime, yerel fixture/pipe smoke ve ISO içerik doğrulaması |
| Yerel araçlar | PASS | EF 10.0.15, SBOM 4.1.5 (mevcut .NET 8 host), Gitleaks 8.30.1, shadcn 4.23.1, ESLint 10.16.0, Prettier 3.10.1, Playwright CLI 1.65.1 |
| Dependency audit | PASS | npm ve solution/izole .NET projelerinde kullanılan kaynaklarda açık bildirilmedi |
| Microsoft offline Evergreen x64 | PASS | Geçerli Microsoft Authenticode ve SignTool exit 0. Dosya hash'i doğrulama kaydında |
| GitHub-hosted CI/CodeQL | NOT RUN | Yerel depo, remote ve GitHub yetkisi yok. Yerel build/test ayrı kanıt |
| MSI/Burn Windows kurulumu, rollback ve locale | NOT RUN | P03 erken kurulum sınaması ve P14 nihai kabul kapsamı |

21. **Build:** Solution Release ve format check `PASS`, 0 uyarı/0 hata. Vite statik build `PASS`. WPF uyumluluk, ETW ve Named Pipe Release `PASS`. WiX Bal ve Util içeren kilit restore sonrası MSI/Burn Release `PASS`. Aşağıdaki dosyalar imzasız build fixture'larıdır.

| Artifact | Boyut | SHA-256 |
|---|---:|---|
| WireVanta-Phase01-Probe.msi | 32.768 byte | `351A432C2B33F0B7B9E107E66371D08757F3CA7CB0A85306832AC1451EE5A4E6` |
| WireVanta-Phase01-Bundle-Probe.exe | 1.097.191 byte | `41C8BD4106120F24157D40407A129D6B8DBAA4CE039C40C8CD3A3851D648B2E4` |

22. **Performans:** Bootstrap coverage 4/4 satır, ölçülebilir branch yok. React fixture 6/6 satır. Bu veriler yalnız başlangıç kapsamı. Ürün performansı, ETW doğruluğu ve soak `NOT RUN`.

## 23–28. Kabul, hata, risk, engel ve tekrar

23. **Kabul:** T01, T02, T03 ve T05 PASS. T04 standart kullanıcı gRPC ve sentetik alt testleri PASS. Gerçek LocalService ölçümü, aynı katmanda ≤%10 atfedilen byte farkı, lifecycle, sıfır loss ve LocalService gRPC SKIPPED. Kullanıcı bu istisnayla fazı kapattı.
24. **Düzeltilen başarısız denemeler:** JSON Schema ilk compile'da JsonElement bekledi. Uyarlamadan sonra build ve runtime geçti. WPF ilk izole çağrısı timeout oldu. Probe profilini build dizinine alıp normal kullanıcı bağlamında yeniden çalıştırınca yerel render geçti. WiX Util eklendiğinde eski lock dosyası NU1004 verdi. Lock yenilendi, locked restore/build tekrar geçti. SBOM .NET 10-only host'ta net8 runtime bulamadı. Kurulu .NET 8 host ile 4.1.5 çalıştı. SDK ilk çalıştırmada development certificate bildirimi verdi. CurrentUser store kontrolünde yalnız 25 Kasım 2025 ve 15 Ekim 2026 tarihli sertifikalar vardı. Sonraki CLI scriptlerinde otomatik sertifika, global-tool PATH ekleme ve telemetry opt-out süreç kapsamında ayarlandı.
25. **Risk:** Standart kullanıcı erişim reddi gerçek LocalService yeteneğini belirlemez. ETW küçük TCP/UDP aktarımlarında socketteki byte referansıyla bire bir eşleşme arar. Bu kontrol normal yükteki %10 sınırının başlık farkını gizlemesini önler. VM kanıtı ve imzalayıcı erişimi açık. [Installer ön kontrolü](../../development/installer-readiness.md).
26. **Engellenen ve çalıştırılmayan:** Gerçek LocalService ETW ve pipe VM sınaması SKIPPED. İlk commit öncesi GitHub CI ve sonraki fazlara ait testler NOT RUN. Ana sistemde servis kaydı yapılmadı.
27. **Manuel doğrulama:** [WireVanta-Test komutları](../../development/windows-test-vm.md). ISO `artifacts/feasibility/phase01-vm/WireVanta-Phase01-VM-win-x64.iso`, SHA-256 `8A4E897F4E66A974A2B189AB436E9B7A5B71F2DDC653D896681B4ED4EBD86D91`. Guest betiği iki LocalService testi, pipe ACL/SCM PID/zero TCP ve temizliği tek Run.txt dosyasında raporlar.
28. **Çalıştırma:** Geliştirme temelini `scripts/setup/check-prerequisites.ps1`, `scripts/setup/restore-dependencies.ps1 -Locked`, `scripts/build/build-backend.ps1` ve `scripts/test/run-backend-tests.ps1` ile doğrula. Ürün uygulaması bu fazda başlamaz.

## 29–32. Ağaç, Git ve sonraki durum

29. **Güncel klasör ağacı:**

~~~text
WireVanta/
  .git/                         yerel, henüz commit yok
  .qodo/                        mevcut kullanıcı ağacı
  .github/                     CI, Dependabot, PR şablonu
  .vscode/                     solution ve eklenti ayarı
  backend/src/BuildingBlocks/  SharedKernel
  config/quality/              merkezi coverage politikası
  docs/                        architecture, development, engineering, roadmap, security
  scripts/                     setup, build, test
  tests/backend/Unit/          SharedKernel testleri
  tools/diagnostics/feasibility/
      .config/                 yerel dotnet araç manifesti
      DotNetCompatibility/
      FrontendCompatibility/
      EtwProbe/
      NamedPipeProbe/
      InstallerProbe/{Msi,Bundle}/
  .tools/                      yerel SDK/Node ve araçlar, Git dışında
  artifacts/                   gerçek test ve payload kanıtı, Git dışında
  WireVanta.sln                kök yönetişim ve build manifestleri
~~~

30. **Git:** Kullanıcı ilk fazın HmzT270/WireVanta deposuna commit ve push edilmesini onayladı.
31. **Hazırlık:** Kullanıcının genel yetkisiyle Phase 02 başlar.
32. **Faz commit özeti:**

~~~text
feature: WireVanta proje temelini ve fizibilite problarını hazırla
- Onaylı master planı, faz kayıtlarını ve ajan kurallarını ekle
- Sabit araç zinciriyle solution, test ve CI temelini kur
- ETW, Named Pipes, WebView2 ve WiX doğrulama problarını ekle
~~~

<details>
<summary>Oluşturulan 96 dosyanın tam listesi</summary>

~~~text
.editorconfig
.gitattributes
.github/dependabot.yml
.github/pull_request_template.md
.github/workflows/ci.yml
.gitignore
.nvmrc
.vscode/extensions.json
.vscode/settings.json
AGENTS.md
CHANGELOG.md
CLAUDE.md
CONTRIBUTING.md
Directory.Build.props
Directory.Packages.props
README.md
SECURITY.md
THIRD-PARTY-NOTICES.md
WireVanta.sln
backend/src/BuildingBlocks/WireVanta.SharedKernel/ByteCount.cs
backend/src/BuildingBlocks/WireVanta.SharedKernel/WireVanta.SharedKernel.csproj
backend/src/BuildingBlocks/WireVanta.SharedKernel/packages.lock.json
config/quality/coverage-policy.json
docs/architecture/decisions/0001-host-and-modular-monolith.md
docs/architecture/decisions/0002-etw-feasibility.md
docs/architecture/decisions/0003-ipc-and-privileged-operations.md
docs/architecture/decisions/0004-sqlite-single-owner.md
docs/architecture/decisions/0005-installer-readiness.md
docs/architecture/folder-structure.md
docs/architecture/overview.md
docs/development/dependency-matrix.md
docs/development/installer-readiness.md
docs/development/prerequisites.md
docs/development/windows-test-vm.md
docs/engineering/coding-standards.md
docs/roadmap/master-plan.md
docs/roadmap/phases/phase-00.md
docs/roadmap/phases/phase-01.md
docs/roadmap/phases/phase-02.md
docs/roadmap/phases/phase-03.md
docs/roadmap/phases/phase-04.md
docs/roadmap/phases/phase-05.md
docs/roadmap/phases/phase-06.md
docs/roadmap/phases/phase-07.md
docs/roadmap/phases/phase-08.md
docs/roadmap/phases/phase-09.md
docs/roadmap/phases/phase-10.md
docs/roadmap/phases/phase-11.md
docs/roadmap/phases/phase-12.md
docs/roadmap/phases/phase-13.md
docs/roadmap/phases/phase-14.md
docs/roadmap/progress.md
docs/roadmap/reports/phase-00-report.md
docs/roadmap/reports/phase-01-report.md
docs/roadmap/roadmap.md
docs/security/security-model.md
global.json
scripts/build/build-backend.ps1
scripts/setup/check-prerequisites.ps1
scripts/setup/restore-dependencies.ps1
scripts/setup/toolchain.ps1
scripts/test/run-backend-tests.ps1
tests/backend/Unit/WireVanta.SharedKernel.Tests/ByteCountTests.cs
tests/backend/Unit/WireVanta.SharedKernel.Tests/WireVanta.SharedKernel.Tests.csproj
tests/backend/Unit/WireVanta.SharedKernel.Tests/packages.lock.json
tools/diagnostics/feasibility/.config/dotnet-tools.json
tools/diagnostics/feasibility/Directory.Packages.props
tools/diagnostics/feasibility/DotNetCompatibility/DotNetCompatibility.csproj
tools/diagnostics/feasibility/DotNetCompatibility/Program.cs
tools/diagnostics/feasibility/DotNetCompatibility/packages.lock.json
tools/diagnostics/feasibility/EtwProbe/EtwProbe.csproj
tools/diagnostics/feasibility/EtwProbe/Program.cs
tools/diagnostics/feasibility/EtwProbe/packages.lock.json
tools/diagnostics/feasibility/FrontendCompatibility/.npmrc
tools/diagnostics/feasibility/FrontendCompatibility/index.html
tools/diagnostics/feasibility/FrontendCompatibility/package-lock.json
tools/diagnostics/feasibility/FrontendCompatibility/package.json
tools/diagnostics/feasibility/FrontendCompatibility/src/main.tsx
tools/diagnostics/feasibility/FrontendCompatibility/src/probe.test.tsx
tools/diagnostics/feasibility/FrontendCompatibility/src/probe.tsx
tools/diagnostics/feasibility/FrontendCompatibility/src/styles.css
tools/diagnostics/feasibility/FrontendCompatibility/tsconfig.json
tools/diagnostics/feasibility/FrontendCompatibility/vite.config.ts
tools/diagnostics/feasibility/InstallerProbe/Bundle/Bundle.wxs
tools/diagnostics/feasibility/InstallerProbe/Bundle/ProbeBundle.wixproj
tools/diagnostics/feasibility/InstallerProbe/Bundle/packages.lock.json
tools/diagnostics/feasibility/InstallerProbe/Msi/Package.wxs
tools/diagnostics/feasibility/InstallerProbe/Msi/ProbeMsi.wixproj
tools/diagnostics/feasibility/InstallerProbe/Msi/packages.lock.json
tools/diagnostics/feasibility/InstallerProbe/Msi/probe.txt
tools/diagnostics/feasibility/NamedPipeProbe/NamedPipeProbe.csproj
tools/diagnostics/feasibility/NamedPipeProbe/Program.cs
tools/diagnostics/feasibility/NamedPipeProbe/packages.lock.json
tools/diagnostics/feasibility/NamedPipeProbe/probe.proto
tools/diagnostics/feasibility/README.md
tools/diagnostics/feasibility/Run-Phase01Vm.ps1
~~~

</details>
