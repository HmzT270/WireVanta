import { expect, test } from '@playwright/test';

test.use({ timezoneId: 'Asia/Shanghai' });

test('reads recorded usage and saves a quota for the selected adapter', async ({
  page,
}) => {
  await page.clock.setFixedTime(new Date('2026-12-04T10:07:00Z'));
  await page.addInitScript(() => {
    const events = new EventTarget();
    const browser = window as Window & { chrome?: object };
    let quota: object = { thresholds: [] };
    const webview = Object.assign(events, {
      postMessage(request: {
        operation: string;
        type: string;
        payload: Record<string, unknown>;
      }) {
        if (request.type !== 'request') return;
        const replies: Record<string, unknown> = {
          'health.get': {
            state: 'ready',
            protocolMajor: 1,
            protocolMinor: 3,
            capabilities: ['history', 'quota'],
          },
          'telemetry.get': {
            observedUtcMs: String(Date.now()),
            adapterStatus: 'ready',
            attributionStatus: 'unavailable',
            connectionStatus: 'ready',
            etwLostEvents: '0',
            queueLostEvents: '0',
            applications: [],
            connections: [],
            adapters: [
              {
                id: 'nic0',
                name: 'Ethernet',
                kind: 'Ethernet',
                up: true,
                downloadBytes: '4096',
                uploadBytes: '1024',
                linkBitsPerSecond: '1000000000',
              },
            ],
          },
          'history.series': { series: [{ key: 'nic0', label: 'Ethernet' }] },
          'history.query': {
            download: '4096',
            upload: '1024',
            recordedMinutes: 15,
            points: [
              {
                startUtcMs: String(Number(request.payload.toUtcMs) - 900_000),
                download: '4096',
                upload: '1024',
                recordedMinutes: 7,
              },
            ],
          },
          'quota.get': quota,
          'report.export': {
            outcome:
              JSON.stringify(request.payload.window) ===
              JSON.stringify({
                category: 'adapter',
                key: 'nic0',
                fromUtcMs: String(Date.parse('2026-12-03T10:15:00Z')),
                toUtcMs: String(Date.parse('2026-12-04T10:15:00Z')),
                grainMinutes: 15,
              })
                ? request.payload.includeLabel
                  ? 'file-error'
                  : request.payload.format === 'json'
                    ? 'cancelled'
                    : 'saved'
                : 'invalid',
          },
        };
        if (
          request.operation === 'quota.save' &&
          request.payload.adapterId === 'nic0'
        ) {
          quota = {
            policy: { ...request.payload, revision: '1' },
            usedBytes: '536870912',
            thresholds: [],
            periodStartUtcMs: '1700000000000',
            periodEndUtcMs: '1700086400000',
          };
          replies['quota.save'] = quota;
        }
        const payload = replies[request.operation];
        queueMicrotask(() =>
          events.dispatchEvent(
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
    Object.defineProperty(
      browser.chrome ?? browser,
      browser.chrome ? 'webview' : 'chrome',
      { value: browser.chrome ? webview : { webview } },
    );
  });
  await page.goto('/#/history');
  await expect(
    page
      .getByRole('region', { name: 'Recorded intervals (UTC)' })
      .getByRole('cell', { name: '4 KiB', exact: true }),
  ).toBeVisible();
  await expect(
    page.getByText(
      'The current interval includes committed measurements so far.',
    ),
  ).toBeVisible();
  await page.getByRole('link', { name: 'Reports' }).click();
  await expect(
    page.getByRole('heading', { level: 1, name: 'Reports' }),
  ).toBeVisible();
  await expect(
    page.getByText(
      'The current interval includes committed measurements so far.',
    ),
  ).toBeVisible();
  await expect(page.getByText('4 KiB', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Save report' }).click();
  await expect(page.getByText('Report saved.', { exact: true })).toBeVisible();
  await page
    .getByRole('combobox', { name: 'File format' })
    .selectOption('json');
  await expect(page.getByText('Report saved.', { exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'Save report' }).click();
  await expect(
    page.getByText('Save cancelled.', { exact: true }),
  ).toBeVisible();
  await page.getByRole('checkbox', { name: /include/i }).check();
  await expect(page.getByText('Save cancelled.', { exact: true })).toHaveCount(
    0,
  );
  await page.getByRole('button', { name: 'Save report' }).click();
  await expect(
    page.getByText('The report could not be written to that file.', {
      exact: true,
    }),
  ).toBeVisible();
  await page.getByRole('link', { name: 'Quotas' }).click();
  await expect(page.getByText('Asia/Shanghai', { exact: false })).toBeVisible();
  await page
    .getByRole('combobox', { name: 'Network adapter' })
    .selectOption('nic0');
  await page.getByRole('spinbutton', { name: 'Limit (GiB)' }).fill('2');
  await page.getByRole('button', { name: 'Save quota' }).click();
  await expect(page.getByText('2 GiB', { exact: true })).toBeVisible();
  await expect(page.getByText('512 MiB', { exact: true })).toBeVisible();
  await expect(page.getByText('1.5 GiB', { exact: true })).toBeVisible();
  await expect(page.getByRole('progressbar')).toHaveAttribute(
    'aria-valuetext',
    '25%',
  );
});
