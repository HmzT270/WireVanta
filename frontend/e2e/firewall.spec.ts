import { expect, test } from '@playwright/test';

test('development presents owned firewall rules without offering a mutation', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const events = new EventTarget();
    const browser = window as Window & { chrome?: object };
    const webview = Object.assign(events, {
      postMessage(request: { operation: string; type: string }) {
        if (request.type !== 'request') return;
        const payload =
          request.operation === 'health.get'
            ? {
                state: 'ready',
                protocolMajor: 1,
                protocolMinor: 2,
                capabilities: ['firewall'],
              }
            : request.operation === 'firewall.get'
              ? {
                  status: 'ready',
                  canModify: false,
                  rules: [
                    { id: 'a'.repeat(32), name: 'fixture.exe', enabled: true },
                  ],
                }
              : undefined;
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
  await page.goto('/#/firewall');
  await expect(page.getByRole('cell', { name: 'fixture.exe' })).toBeVisible();
  await expect(
    page.getByRole('button', { name: 'Disable block' }),
  ).toBeDisabled();
  await expect(
    page.getByRole('button', { name: 'Block outbound' }),
  ).toBeDisabled();
  await expect(
    page.getByText('Firewall changes require the installed WireVanta service'),
  ).toBeVisible();
});
