import { expect, test } from '@playwright/test';

// The service is polled while the user works. A refresh must never move keyboard focus.
test('keeps keyboard focus while live data refreshes', async ({ page }) => {
  await page.addInitScript(() => {
    const bus = new EventTarget();
    let tick = 0;
    const webview = Object.assign(bus, {
      postMessage(request: {
        type: string;
        operation: string;
        requestId: string;
      }) {
        if (request.type !== 'request') return;
        tick++;
        const payload =
          request.operation === 'health.get'
            ? {
                state: 'ready',
                protocolMajor: 1,
                protocolMinor: 0,
                capabilities: [],
              }
            : {
                observedUtcMs: String(1780000000000 + tick * 1000),
                adapterStatus: 'ready',
                attributionStatus: 'unavailable',
                connectionStatus: 'ready',
                etwLostEvents: '0',
                queueLostEvents: '0',
                adapters: [],
                applications: [],
                connections: [
                  // A new connection is listed above the focused row.
                  ...(tick % 2
                    ? [
                        {
                          processId: 41,
                          protocol: 'TCP',
                          localAddress: '127.0.0.1',
                          localPort: 1000 + tick,
                          state: 'Listen',
                        },
                      ]
                    : []),
                  ...[1, 2].map(() => ({
                    processId: 43,
                    protocol: 'UDP',
                    localAddress: '127.0.0.1',
                    localPort: 5353,
                  })),
                ],
              };
        // A slow answer keeps the request in flight long enough to observe.
        setTimeout(
          () =>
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
          300,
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
  await page.goto('/#/connections');
  const rows = page.getByRole('button', { name: '127.0.0.1:5353' });
  await expect(rows).toHaveCount(2);

  const lastFocusLoss = () =>
    page.evaluate(
      () =>
        new Promise<boolean>((resolve) => {
          const focused = document.activeElement;
          const end = performance.now() + 5500;
          const check = () => {
            if (document.activeElement !== focused) resolve(true);
            else if (performance.now() > end) resolve(false);
            else requestAnimationFrame(check);
          };
          check();
        }),
    );

  await rows.nth(1).focus();
  expect(await lastFocusLoss()).toBe(false);
  await page.getByRole('button', { name: 'Refresh status' }).focus();
  expect(await lastFocusLoss()).toBe(false);
});
