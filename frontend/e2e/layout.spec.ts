import { expect, test, type Page } from '@playwright/test';

const routes = [
  '/',
  '/traffic',
  '/applications',
  '/connections',
  '/devices',
  '/adapters',
  '/quality',
  '/firewall',
  '/security',
  '/history',
  '/analytics',
  '/quotas',
  '/reports',
  '/diagnostics',
  '/notifications',
  '/settings',
  '/about',
];
const languages = ['en', 'de', 'tr'] as const;
const themes = ['dark', 'light', 'system'] as const;

async function connect(page: Page) {
  await page.addInitScript(() => {
    const now = Date.now();
    const id = (digit: string) => digit.repeat(64);
    const names = [
      'VirtualBox Host-Only Ethernet Adapter #2',
      'vEthernet (WSL (Hyper-V firewall))',
      'Ethernet',
    ];
    const adapters = names.map((name, index) => ({
      id: `nic${index}`,
      name,
      kind: 'Ethernet',
      classification: index === 2 ? 'ethernet' : 'virtual',
      defaultV4: index !== 1,
      defaultV6: false,
      up: true,
      downloadBytes: '987654321098',
      uploadBytes: '123456789012',
      linkBitsPerSecond: '10000000000',
      downloadPerSecond: 1_250_999_999,
      uploadPerSecond: 987_654_321,
    }));
    const info = {
      observedUtcMs: String(now),
      observedCount: 16384,
      matchedCount: 12345,
      truncated: true,
      sourceState: 'ready',
      nextCursor: 'A'.repeat(32) + '.50',
      previousCursor: 'A'.repeat(32) + '.0',
    };
    const remote = '2001:0db8:85a3:0000:0000:8a2e:0370:7334';
    const replies: Record<string, unknown> = {
      'health.get': {
        state: 'ready',
        protocolMajor: 1,
        protocolMinor: 12,
        capabilities: ['observation-pages', 'network', 'firewall', 'history'],
      },
      'telemetry.get': {
        observedUtcMs: String(now),
        adapterStatus: 'ready',
        attributionStatus: 'ready',
        connectionStatus: 'ready',
        etwLostEvents: '0',
        queueLostEvents: '0',
        adapters,
        applications: [
          {
            processId: 4321,
            name: 'Microsoft.Windows.ClientWebExperience.exe',
            downloadBytes: '987654321098',
            uploadBytes: '123456789012',
          },
        ],
        connections: [],
      },
      'telemetry.applications': {
        info,
        items: ['A', 'B', 'C'].map((digit, index) => ({
          id: id(digit),
          metadataVerified: true,
          processCount: 12,
          application: {
            name: ['msedgewebview2', 'Antimalware Service', 'svchost'][index],
            processId: 0,
            downloadBytes: '987654321098',
            uploadBytes: '123456789012',
          },
          processes: [
            {
              processId: 251,
              createdFileTime: '1780000001',
              downloadBytes: '1024',
              uploadBytes: '1024',
            },
          ],
        })),
      },
      'telemetry.connections': {
        info,
        items: ['A', 'B'].map((digit) => ({
          id: id(digit),
          ownerName: 'msedgewebview2',
          connection: {
            processId: 41234,
            protocol: 'TCP',
            localAddress: remote,
            localPort: 65535,
            remoteAddress: remote,
            remotePort: 65534,
            state: 'Established',
          },
        })),
      },
      'network.get': {
        adapters: adapters.map((adapter) => ({
          ...adapter,
          canReadNeighbors: true,
          addresses: ['192.168.100.105', 'fe80::85a3:8a2e:370:7334'],
          gateways: ['192.168.100.101'],
          dnsServers: ['192.168.100.101', remote],
        })),
        quality: {
          status: 'ready',
          adapterId: 'nic2',
          target: '192.168.100.101',
          roundTripMs: 1234,
          jitterMs: 123.4,
          timeoutPercent: 12.5,
          samples: [
            { observedUtcMs: String(now - 5000), roundTripMs: 4 },
            { observedUtcMs: String(now), roundTripMs: 1234 },
          ],
        },
      },
      'network.neighbors': {
        neighbors: [
          {
            id: id('D'),
            address: 'fe80::85a3:8a2e:370:7334',
            hardwareAddress: '00:11:22:33:44:55',
            state: 'Reachable',
            firstSeenUtcMs: String(now - 60000),
            lastSeenUtcMs: String(now),
          },
        ],
      },
      'firewall.get': {
        status: 'ready',
        canModify: true,
        rules: [
          { id: 'a'.repeat(32), name: 'ObservedApplication', enabled: true },
        ],
        applications: [
          {
            processId: 41234,
            name: 'Microsoft.Windows.ClientWebExperience',
            createdFileTime: '133990555000012345',
          },
        ],
      },
      'security.get': {
        events: ['application', 'device', 'firewall', 'anomaly'].map(
          (kind) => ({
            kind,
            label: 'msedgewebview2',
            observedUtcMs: String(now),
          }),
        ),
      },
      'history.series': {
        series: adapters.map(({ id: key, name: label }) => ({ key, label })),
      },
      'quota.get': {
        policy: {
          adapterId: 'nic0',
          limitBytes: '1099511627776',
          schedule: 'monthly',
          billDay: 31,
          timeZone: 'Turkey Standard Time',
          customStartUtcMs: '0',
          customEndUtcMs: '0',
          revision: '1',
        },
        usedBytes: '987654321098',
        projectedBytes: '1987654321098',
        thresholds: [75, 90],
        periodStartUtcMs: String(now - 86_400_000),
        periodEndUtcMs: String(now + 86_400_000),
      },
      'diagnostics.get': {
        runs: [
          {
            id: 'run-1',
            observedUtcMs: String(now),
            adapter: 'ready',
            gateway: 'unreachable',
            dns: 'skipped',
            roundTripMs: '1234',
          },
        ],
      },
      'notifications.get': {
        events: ['quota', 'outage', 'firewall', 'anomaly'].map(
          (kind, index) => ({
            id: id(String(index)),
            kind,
            code: kind === 'quota' ? '75' : 'verified',
            observedUtcMs: String(now),
            read: index > 1,
          }),
        ),
      },
      'notifications.popup': { outcome: 'ok' },
      'analytics.anomalies': {
        events: [35891.8, 1234567.8, 5].map((score, index) => ({
          id: id(String(index)),
          adapterName: ['Ethernet', 'Wi-Fi', 'vEthernet (WSL)'][index],
          startUtcMs: String(now - 60000),
          measuredBytes: '987654321098',
          averageBytes: 1_250_999.5,
          deviationBytes: 35,
          baselineMinutes: 60,
          score,
          dismissed: index === 2,
        })),
      },
      'desktop.get': {
        closeToTray: false,
        startupAvailable: true,
        startupEnabled: false,
        outcome: 'ok',
      },
      'desktop.locale': { outcome: 'ok' },
      'desktop.readers': { outcome: 'member', serviceState: 'running' },
    };
    const bus = new EventTarget();
    const webview = Object.assign(bus, {
      postMessage(request: {
        operation: string;
        type: string;
        payload: Record<string, unknown>;
      }) {
        if (request.type !== 'request') return;
        const usage = {
          download: '987654321098',
          upload: '123456789012',
          recordedMinutes: 43200,
        };
        const payload =
          request.operation === 'history.query'
            ? {
                ...usage,
                points: [2, 1].map((step) => ({
                  ...usage,
                  startUtcMs: String(
                    Number(request.payload.toUtcMs) - step * 900_000,
                  ),
                  recordedMinutes: 15,
                })),
              }
            : replies[request.operation];
        queueMicrotask(() =>
          bus.dispatchEvent(
            new MessageEvent('message', {
              data: {
                ...request,
                type: 'response',
                status: payload ? 'ok' : 'error',
                payload,
                error: payload ? null : { code: 'UNAVAILABLE' },
              },
            }),
          ),
        );
      },
    });
    const browser = (window as Window & { chrome?: object }).chrome;
    Object.defineProperty(browser ?? window, browser ? 'webview' : 'chrome', {
      value: browser ? webview : { webview },
    });
  });
}

async function prefer(page: Page, language: string, theme: string) {
  await page.evaluate(
    (preferences) =>
      localStorage.setItem(
        'wirevanta.preferences',
        JSON.stringify(preferences),
      ),
    { language, theme },
  );
}

async function open(page: Page, route: string) {
  await page.evaluate((hash) => {
    location.hash = hash;
  }, route);
  await expect(page.locator(`nav a[href="#${route}"]`)).toHaveAttribute(
    'aria-current',
    'page',
  );
  await expect(page.locator('main h1')).toBeVisible();
  await expect(page.locator('main .chart-placeholder')).toHaveCount(0);
  // Measure once the mocked replies have been rendered and the page is quiet.
  await page.evaluate(async () => {
    await document.fonts.ready;
    await new Promise<void>((resolve) => {
      const finish = () => {
        observer.disconnect();
        resolve();
      };
      let timer = setTimeout(finish, 100);
      const observer = new MutationObserver(() => {
        clearTimeout(timer);
        timer = setTimeout(finish, 100);
      });
      observer.observe(document.querySelector('main')!, {
        childList: true,
        characterData: true,
        subtree: true,
      });
    });
  });
}

function layoutDefects(page: Page) {
  return page.evaluate(() => {
    const defects: string[] = [];
    const name = (element: Element) =>
      `${element.tagName.toLowerCase()}.${element.className} "${(element.textContent ?? '').trim().slice(0, 60)}"`;
    const root = document.documentElement;
    if (root.scrollWidth > root.clientWidth) defects.push('page overflow');
    const context = document.createElement('canvas').getContext('2d')!;
    for (const select of document.querySelectorAll('select')) {
      const style = getComputedStyle(select);
      context.font = style.font;
      const text = select.selectedOptions[0]?.textContent ?? '';
      // Chromium reserves room for the closed select's arrow inside its content box.
      const room =
        select.clientWidth -
        parseFloat(style.paddingLeft) -
        parseFloat(style.paddingRight) -
        18;
      const needed = context.measureText(text).width;
      if (needed > room)
        defects.push(`select "${text}" needs ${needed} of ${room}`);
    }
    for (const cell of document.querySelectorAll(
      'td[data-numeric="true"], th[data-numeric="true"]',
    )) {
      const range = document.createRange();
      range.selectNodeContents(cell);
      const lines = new Set(
        [...range.getClientRects()].map((rect) => Math.round(rect.top)),
      );
      if (cell.tagName === 'TD' && lines.size > 1)
        defects.push(`number on ${lines.size} lines: ${name(cell)}`);
      if (range.getBoundingClientRect().width > cell.clientWidth)
        defects.push(`number outside its cell: ${name(cell)}`);
    }
    // A date, time or amount may wrap between its parts, never inside one.
    for (const cell of document.querySelectorAll('td, th, dd, li, p')) {
      const texts = document.createTreeWalker(cell, NodeFilter.SHOW_TEXT);
      for (let text = texts.nextNode(); text; text = texts.nextNode()) {
        for (const part of (text.nodeValue ?? '').matchAll(/\S+/g)) {
          if (!/^\d[\d.,:/]*%?$/.test(part[0])) continue;
          const range = document.createRange();
          range.setStart(text, part.index);
          range.setEnd(text, part.index + part[0].length);
          const lines = new Set(
            [...range.getClientRects()].map((rect) => Math.round(rect.top)),
          );
          if (lines.size > 1) defects.push(`split value ${part[0]}`);
        }
      }
    }
    for (const button of document.querySelectorAll('td .table-link')) {
      if (!['start', 'left'].includes(getComputedStyle(button).textAlign))
        if (button.getBoundingClientRect().height > 40)
          defects.push(`wrapped link is centred: ${name(button)}`);
    }
    for (const element of document.querySelectorAll(
      'main *, header *, nav *',
    )) {
      const style = getComputedStyle(element);
      if (
        element.clientWidth > 1 &&
        element.scrollWidth > element.clientWidth + 1 &&
        !['auto', 'scroll'].includes(style.overflowX) &&
        style.display !== 'inline' &&
        !(element instanceof SVGElement) &&
        !(element instanceof HTMLInputElement)
      )
        defects.push(`clipped: ${name(element)}`);
    }
    return defects;
  });
}

// CSS viewport of the minimum window and of full screens at 100-200 percent scaling.
const screens = [
  [1024, 640, 2],
  [1280, 720, 1.5],
  [1536, 864, 1.25],
  [1920, 1080, 1],
  [2560, 1440, 1],
] as const;
for (const [index, language] of languages.entries()) {
  for (const [offset, [width, height, scale]] of screens.entries()) {
    test(`all pages show whole labels and numbers in ${language} at ${width}x${height} and ${scale * 100}%`, async ({
      browser,
      baseURL,
    }) => {
      const context = await browser.newContext({
        baseURL,
        viewport: { width, height },
        deviceScaleFactor: scale,
      });
      const page = await context.newPage();
      await connect(page);
      await page.goto('/');
      await prefer(page, language, themes[(index + offset) % themes.length]!);
      await page.reload();
      const found: string[] = [];
      for (const route of routes) {
        await open(page, route);
        for (const defect of await layoutDefects(page))
          found.push(`${route} ${defect}`);
      }
      await context.close();
      expect(found).toEqual([]);
    });
  }
}
