import { expect, test } from '@playwright/test';

test('explains an anomaly and lets the user mark or restore it', async ({
  page,
}) => {
  await page.setViewportSize({ width: 1920, height: 1080 });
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
          'history.series': { series: [{ key: 'nic0', label: 'Ethernet' }] },
          'history.query': {
            points: [
              {
                startUtcMs: String(Number(request.payload.toUtcMs) - 900_000),
                download: '1048576',
                upload: '0',
                recordedMinutes: 15,
              },
            ],
            download: '1048576',
            upload: '0',
            recordedMinutes: 15,
          },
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
  const region = page.getByRole('region', { name: /unusual usage/i }).last();
  const fits = () =>
    region.evaluate((element) => element.scrollWidth <= element.clientWidth);
  await page.evaluate(() => document.fonts.ready.then(() => undefined));
  await expect.poll(fits).toBe(true);
  await page.setViewportSize({ width: 640, height: 420 });
  await expect.poll(fits).toBe(false);
  await region.focus();
  await page.keyboard.press('ArrowRight');
  await expect
    .poll(() => region.evaluate((element) => element.scrollLeft))
    .toBeGreaterThan(0);
  await page.setViewportSize({ width: 1920, height: 1080 });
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

  for (const [language, heading] of [
    ['de', 'Referenzmittelwert'],
    ['tr', 'Referans ortalaması'],
  ]) {
    await page.evaluate((language) => {
      localStorage.setItem(
        'wirevanta.preferences',
        JSON.stringify({ language, theme: 'light' }),
      );
    }, language);
    await page.reload();
    const header = page.getByRole('columnheader', { name: heading });
    await expect(header).toBeVisible();
    const values = page.locator('.analytics-layout .metric-grid strong');
    await expect(values).toHaveCount(6);
    await page.evaluate(() => document.fonts.ready.then(() => undefined));
    await expect
      .poll(() =>
        values.evaluateAll((elements) => {
          const positions = elements.map(
            (element) => element.getBoundingClientRect().top,
          );
          return Math.max(...positions) - Math.min(...positions);
        }),
      )
      .toBeLessThanOrEqual(1);
    await expect
      .poll(() =>
        header.evaluate((element) => {
          const region = element.closest('.table-scroll')!;
          return region.scrollWidth <= region.clientWidth;
        }),
      )
      .toBe(true);
  }
});
