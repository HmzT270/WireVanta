import { expect, test } from '@playwright/test';

test('requires an adapter for passive discovery and keeps a local device label', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const events = new EventTarget();
    const browser = window as Window & { chrome?: object };
    const webview = Object.assign(events, {
      postMessage(request: {
        operation: string;
        type: string;
        payload: { adapterId?: string };
      }) {
        if (request.type !== 'request') return;
        let payload: unknown;
        if (request.operation === 'health.get') {
          payload = {
            state: 'ready',
            protocolMajor: 1,
            protocolMinor: 1,
            capabilities: ['network'],
          };
        } else if (request.operation === 'network.get') {
          payload = {
            adapters: [
              {
                id: 'nic0',
                name: 'Ethernet',
                kind: 'Ethernet',
                up: true,
                canReadNeighbors: true,
                addresses: ['192.168.1.5'],
                gateways: ['192.168.1.1'],
                dnsServers: ['192.168.1.1'],
              },
            ],
            quality: {
              status: 'ready',
              adapterId: 'nic0',
              target: '192.168.1.1',
              roundTripMs: 4,
              timeoutPercent: 0,
              samples: [{ observedUtcMs: '1700000000000', roundTripMs: 4 }],
            },
          };
        } else if (
          request.operation === 'network.neighbors' &&
          request.payload.adapterId === 'nic0'
        ) {
          payload = {
            neighbors: [
              {
                id: 'A'.repeat(64),
                address: '192.168.1.1',
                hardwareAddress: '00:11:22:33:44:55',
                state: 'Reachable',
                firstSeenUtcMs: '1700000000000',
                lastSeenUtcMs: '1700000000000',
              },
            ],
          };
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
  await page.goto('/#/devices');
  const refresh = page.locator('main').getByRole('button', { name: 'Refresh' });
  await expect(refresh).toBeDisabled();
  await page.locator('main').getByRole('combobox').selectOption('nic0');
  await refresh.click();
  const label = page.getByRole('textbox', { name: 'Device label 192.168.1.1' });
  await label.pressSequentially('Gateway');
  await expect(label).toHaveValue('Gateway');
  await page.getByRole('button', { name: 'Cancel' }).click();
  await expect(label).toHaveValue('');
  await label.fill('Gateway');
  await page.getByRole('button', { name: 'Save label' }).click();
  await expect(
    page
      .getByRole('status')
      .filter({ hasText: 'Label saved on this profile.' }),
  ).toBeVisible();
  await page.reload();
  await page.locator('main').getByRole('combobox').selectOption('nic0');
  await refresh.click();
  await expect(label).toHaveValue('Gateway');
  await page.getByRole('link', { name: 'Connection quality' }).click();
  await expect(
    page.getByRole('strong').filter({ hasText: '4 ms' }),
  ).toBeVisible();
  await expect(
    page.getByRole('img', { name: 'Local gateway' }).locator('svg'),
  ).toBeVisible();
});
