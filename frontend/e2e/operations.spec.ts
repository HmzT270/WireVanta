import { expect, test } from '@playwright/test';

test('local diagnostics skip DNS by default and notification read state updates', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const events = new EventTarget();
    const browser = window as Window & { chrome?: object };
    const runs: object[] = [];
    const notice = {
      id: 'A'.repeat(64),
      kind: 'quota',
      code: '75',
      observedUtcMs: String(Date.now()),
      read: false,
    };
    const webview = Object.assign(events, {
      postMessage(request: {
        operation: string;
        type: string;
        payload: Record<string, unknown>;
      }) {
        if (request.type !== 'request') return;
        let payload: unknown;
        switch (request.operation) {
          case 'health.get':
            payload = {
              state: 'ready',
              protocolMajor: 1,
              protocolMinor: 4,
              capabilities: [],
            };
            break;
          case 'diagnostics.get':
            payload = { runs: [...runs] };
            break;
          case 'diagnostics.run':
            if (
              request.payload.allowExternal === false &&
              request.payload.externalHost === ''
            ) {
              payload = {
                id: 'run-1',
                observedUtcMs: String(Date.now()),
                adapter: 'ready',
                gateway: 'ready',
                dns: 'skipped',
                roundTripMs: '4',
              };
              runs.unshift(payload as object);
            }
            break;
          case 'notifications.get':
            payload = { events: [{ ...notice }] };
            break;
          case 'notifications.read':
            if (request.payload.id === notice.id) {
              notice.read = true;
              payload = { outcome: 'read' };
            }
            break;
        }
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
  await page.goto('/#/diagnostics');
  await expect(page.getByRole('checkbox')).not.toBeChecked();
  await page.getByRole('button', { name: 'Run diagnostics' }).click();
  await expect(page.getByRole('cell', { name: 'Skipped' })).toBeVisible();
  await page.getByRole('link', { name: 'Notifications' }).click();
  await expect(
    page.getByRole('checkbox', { name: 'Show Windows notifications' }),
  ).not.toBeChecked();
  await expect(page.getByText('75% threshold reached.')).toBeVisible();
  await page.getByRole('button', { name: 'Mark as read' }).click();
  await expect(
    page.getByRole('cell', { name: 'Read', exact: true }),
  ).toBeVisible();
});
