import { expect, test } from '@playwright/test';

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
