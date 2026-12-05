import { expect, test } from '@playwright/test';

test('renders measured rates and filters protocol and address family', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const bus = new EventTarget();
    const webview = Object.assign(bus, {
      postMessage(request: {
        type: string;
        operation: string;
        requestId: string;
      }) {
        if (request.type !== 'request') return;
        const payload =
          request.operation === 'health.get'
            ? {
                state: 'ready',
                protocolMajor: 1,
                protocolMinor: 0,
                capabilities: [],
              }
            : {
                observedUtcMs: '1780000000000',
                adapterStatus: 'ready',
                attributionStatus: 'unavailable',
                connectionStatus: 'ready',
                etwLostEvents: '0',
                queueLostEvents: '0',
                adapters: [
                  {
                    id: 'fixture0',
                    name: 'Ethernet',
                    kind: 'Ethernet',
                    up: true,
                    downloadBytes: '1048576',
                    uploadBytes: '2048',
                    linkBitsPerSecond: '1000000000',
                    downloadPerSecond: 2048,
                    uploadPerSecond: 256,
                  },
                ],
                applications: [],
                connections: [
                  {
                    processId: 42,
                    protocol: 'TCP',
                    localAddress: '127.0.0.1',
                    localPort: 3444,
                    state: 'Listen',
                  },
                  {
                    processId: 43,
                    protocol: 'UDP',
                    localAddress: '::1',
                    localPort: 5454,
                  },
                ],
              };
        queueMicrotask(() =>
          bus.dispatchEvent(
            new MessageEvent('message', {
              data: {
                ...request,
                version: 1,
                type: 'response',
                status: 'ok',
                payload,
              },
            }),
          ),
        );
      },
    });
    const browser = window as Window & { chrome?: object };
    Object.defineProperty(
      browser.chrome ?? browser,
      browser.chrome ? 'webview' : 'chrome',
      { value: browser.chrome ? webview : { webview } },
    );
  });
  await page.goto('/');
  await expect(page.getByText('2 KiB/s')).toBeVisible();
  await expect(
    page
      .getByRole('img', { name: 'Download and upload speed over time' })
      .locator('svg'),
  ).toBeVisible();
  await page
    .getByRole('navigation', { name: 'Network' })
    .getByRole('link', { name: 'Connections' })
    .click();
  await expect(
    page.getByRole('cell', { name: '127.0.0.1:3444' }),
  ).toBeVisible();
  const detail = page.getByRole('button', { name: '127.0.0.1:3444' });
  await detail.press('Enter');
  await expect(detail).toHaveAttribute('aria-pressed', 'true');
  await expect(
    page.getByRole('heading', { name: 'Connection details' }),
  ).toBeVisible();
  await page.getByLabel('Address family').selectOption('6');
  await expect(page.getByRole('cell', { name: '[::1]:5454' })).toBeVisible();
  await expect(
    page.getByRole('heading', { name: 'Connection details' }),
  ).toHaveCount(0);
  await expect(page.getByRole('cell', { name: '127.0.0.1:3444' })).toHaveCount(
    0,
  );
  await page
    .getByRole('combobox', { name: 'Protocol', exact: true })
    .selectOption('TCP');
  await expect(
    page.getByText('No connections match these filters.'),
  ).toBeVisible();
});

test('uses server paging and keeps filtering independent of the visible rows', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const bus = new EventTarget();
    const webview = Object.assign(bus, {
      postMessage(request: {
        type: string;
        operation: string;
        payload: Record<string, unknown>;
      }) {
        if (request.type !== 'request') return;
        const forward = 'A'.repeat(32) + '.50';
        const back = 'A'.repeat(32) + '.0';
        const first =
          !request.payload.cursor || request.payload.cursor === back;
        const fixture =
          request.payload.search === 'target 251'
            ? 'Target 251'
            : first
              ? 'First observed app'
              : 'Next observed app';
        const payload =
          request.operation === 'health.get'
            ? {
                state: 'ready',
                protocolMajor: 1,
                protocolMinor: 12,
                capabilities: ['observation-pages'],
              }
            : request.operation === 'telemetry.applications'
              ? {
                  info: {
                    observedUtcMs: '1780000000000',
                    observedCount: 300,
                    matchedCount: request.payload.search ? 1 : 300,
                    truncated: false,
                    sourceState: 'ready',
                    nextCursor: !request.payload.search && first ? forward : '',
                    previousCursor:
                      !request.payload.search && !first ? back : '',
                  },
                  items: [
                    {
                      id: 'A'.repeat(64),
                      metadataVerified: true,
                      processCount: 2,
                      application: {
                        name: fixture,
                        processId: 0,
                        downloadBytes: '4096',
                        uploadBytes: '2048',
                      },
                      processes: [
                        {
                          processId: 251,
                          createdFileTime: '1780000001',
                          downloadBytes: '1024',
                          uploadBytes: '1024',
                        },
                        {
                          processId: 252,
                          createdFileTime: '1780000002',
                          downloadBytes: '3072',
                          uploadBytes: '1024',
                        },
                      ],
                    },
                  ],
                }
              : undefined;
        queueMicrotask(() =>
          bus.dispatchEvent(
            new MessageEvent('message', {
              data: {
                ...request,
                version: 1,
                type: 'response',
                status: payload ? 'ok' : 'error',
                payload,
              },
            }),
          ),
        );
      },
    });
    const browser = window as Window & { chrome?: object };
    Object.defineProperty(
      browser.chrome ?? browser,
      browser.chrome ? 'webview' : 'chrome',
      {
        value: browser.chrome ? webview : { webview },
      },
    );
  });
  await page.goto('/#/applications');
  await expect(
    page.getByRole('button', { name: 'First observed app' }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'Next page' }).click();
  await expect(
    page.getByRole('button', { name: 'Next observed app' }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'Previous page' }).click();
  await expect(
    page.getByRole('button', { name: 'First observed app' }),
  ).toBeVisible();
  await page.getByRole('searchbox').fill('target 251');
  await page.getByRole('button', { name: 'Target 251' }).click();
  await expect(
    page.getByText('1 matching entries in 300 observed.'),
  ).toBeVisible();
  await expect(page.getByText(/PID 252/)).toBeVisible();
});
