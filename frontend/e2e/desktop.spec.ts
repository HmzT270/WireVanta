import { expect, test } from '@playwright/test';

test('reader onboarding sends no identity and requires Windows sign-in after membership changes', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const transport = new EventTarget();
    let granted = false;
    const webview = Object.assign(transport, {
      postMessage(request: {
        type: string;
        operation: string;
        payload: Record<string, unknown>;
      }) {
        if (request.type !== 'request') return;
        if (
          request.operation === 'desktop.readers.request' &&
          Object.keys(request.payload).length === 0
        )
          granted = true;
        const payload =
          request.operation === 'desktop.readers' ||
          request.operation === 'desktop.readers.request'
            ? { outcome: granted ? 'sign-in-required' : 'eligible' }
            : undefined;
        queueMicrotask(() =>
          transport.dispatchEvent(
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
  await page.goto('/');
  const dialogue = page.getByRole('region', { name: 'Local service access' });
  await dialogue.getByRole('button', { name: 'Request access' }).click();
  await expect(dialogue.getByRole('status')).toHaveText(
    /Sign out of Windows and sign back in/,
  );
  await expect(
    dialogue.getByRole('button', { name: 'Request access' }),
  ).toHaveCount(0);
  await expect(page.getByText(/Start the WireVanta service/)).toHaveCount(0);
  await expect(page.getByText(/Could not reach the local service/)).toHaveCount(
    0,
  );
});

for (const [state, copy] of [
  ['not-installed', 'WireVanta service is not installed'],
  ['stopped', 'Start the WireVanta service, then refresh the connection.'],
  ['starting', 'Starting'],
  ['running', 'Could not reach the local service. Refresh the connection.'],
  ['unknown', 'Could not reach the local service. Refresh the connection.'],
] as const) {
  test(`uses only verified SCM information for ${state} service guidance`, async ({
    page,
  }) => {
    await page.addInitScript((serviceState) => {
      const bus = new EventTarget();
      const webview = Object.assign(bus, {
        postMessage(request: {
          operation: string;
          type: string;
          version: number;
        }) {
          if (request.type !== 'request') return;
          const isAccess = request.operation === 'desktop.readers';
          queueMicrotask(() =>
            bus.dispatchEvent(
              new MessageEvent('message', {
                data: {
                  ...request,
                  type: 'response',
                  status: isAccess ? 'ok' : 'error',
                  payload: isAccess
                    ? { outcome: 'unavailable', serviceState }
                    : null,
                  error: isAccess ? null : { code: 'UNAVAILABLE' },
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
    }, state);
    await page.goto('/');
    const connection = page.getByRole('region', { name: 'Service connection' });
    await expect(connection.getByRole('strong')).toHaveText('Disconnected');
    await expect(connection.getByText(copy, { exact: true })).toBeVisible();
    if (state !== 'stopped') {
      await expect(page.getByText(/^Start the WireVanta service/)).toHaveCount(
        0,
      );
    }
  });
}

test('uses the native install language for a new profile and preserves existing preferences', async ({
  page,
}) => {
  await page.addInitScript(() =>
    Object.defineProperty(window, 'wirevantaInitialLocale', { value: 'tr' }),
  );
  await page.goto('/');
  await expect(
    page.getByRole('heading', { level: 1, name: 'Genel bakış' }),
  ).toBeVisible();
  await page.evaluate(() =>
    localStorage.setItem(
      'wirevanta.preferences',
      JSON.stringify({ theme: 'dark', language: 'de' }),
    ),
  );
  await page.reload();
  await expect(
    page.getByRole('heading', { level: 1, name: 'Übersicht' }),
  ).toBeVisible();
});

test('desktop preferences, keyboard skip and brand survive responsive navigation', async ({
  page,
}) => {
  await page.addInitScript(() => {
    const events = new EventTarget();
    const browser = window as Window & { chrome?: object };
    const desktop = {
      closeToTray: false,
      startupAvailable: false,
      startupEnabled: false,
      outcome: 'ok',
    };
    const webview = Object.assign(events, {
      postMessage(request: {
        type: string;
        operation: string;
        payload: Record<string, unknown>;
      }) {
        if (request.type !== 'request') return;
        let payload: unknown;
        if (request.operation === 'health.get') {
          payload = {
            state: 'ready',
            protocolMajor: 1,
            protocolMinor: 5,
            capabilities: [],
          };
        } else if (request.operation === 'desktop.get') {
          payload = { ...desktop };
        } else if (request.operation === 'desktop.save') {
          desktop.closeToTray = request.payload.closeToTray === true;
          payload = { ...desktop };
        } else if (request.operation === 'desktop.locale') {
          payload = { outcome: 'ok' };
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
  await page.setViewportSize({ width: 1366, height: 768 });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible();
  await page.keyboard.press('Tab');
  await expect(page.locator('.skip-link')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator('main')).toBeFocused();
  await expect(page.locator('.brand-icon-dark')).toBeVisible();
  await page.getByRole('button', { name: 'Collapse navigation' }).click();
  await expect(page.locator('.workspace')).toHaveAttribute(
    'data-compact',
    'true',
  );
  await page.getByRole('link', { name: 'Settings' }).click();
  await expect(page.locator('main')).toBeFocused();
  await page.getByRole('radio', { name: 'Light' }).check();
  await expect(page.locator('.brand-icon-light')).toBeVisible();
  await expect(
    page.getByRole('switch', { name: 'Start with Windows' }),
  ).toBeDisabled();
  const tray = page.getByRole('switch', {
    name: 'Keep WireVanta in the notification area',
  });
  await tray.click();
  await expect(tray).toBeChecked();
  await page.setViewportSize({ width: 640, height: 420 });
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth),
  ).toBeLessThanOrEqual(640);
});
