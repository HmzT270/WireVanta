import { expect, test } from '@playwright/test';

test('explains an anomaly and lets the user mark or restore it', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const bus = new EventTarget();
    const browser = window as Window & { chrome?: object };
    const anomaly = {
      id: 'A'.repeat(64),
      adapterName: 'Ethernet',
      startUtcMs: String(Date.now() - 60000),
      measuredBytes: '524288',
      averageBytes: 65536,
      deviationBytes: 16384,
      baselineMinutes: 45,
      score: 5,
      dismissed: false,
    };
    const webview = Object.assign(bus, {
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
            protocolMinor: 5,
            capabilities: [],
          },
          'history.series': { series: [] },
          'analytics.anomalies': { events: [{ ...anomaly }] },
        };
        if (
          request.operation === 'analytics.feedback' &&
          request.payload.id === anomaly.id
        ) {
          anomaly.dismissed = request.payload.dismissed === true;
          replies[request.operation] = {
            outcome: anomaly.dismissed ? 'dismissed' : 'restored',
          };
        }
        const payload = replies[request.operation];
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
    Object.defineProperty(
      browser.chrome ?? browser,
      browser.chrome ? 'webview' : 'chrome',
      { value: browser.chrome ? webview : { webview } },
    );
  });
  await page.goto('/#/analytics');
  await expect(page.getByRole('cell', { name: '512 KiB' })).toBeVisible();
  await expect(page.getByText('45 measured minutes')).toBeVisible();
  await page
    .getByRole('combobox', { name: 'View sensitivity' })
    .selectOption('high');
  await page.getByRole('button', { name: 'Mark as false positive' }).click();
  await expect(
    page.getByRole('button', { name: 'Restore event' }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'Restore event' }).click();
  await expect(
    page.getByRole('button', { name: 'Mark as false positive' }),
  ).toBeVisible();
});
