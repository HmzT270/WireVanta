import { expect, test } from '@playwright/test';

test('shows disconnected state and keeps theme and language at narrow desktop width', async ({
  page,
}) => {
  await page.setViewportSize({ width: 1366, height: 768 });
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Overview' })).toBeVisible();
  await expect(
    page.getByText(
      'Could not reach the local service. Refresh the connection.',
    ),
  ).toBeVisible();
  await page.screenshot({ path: '../artifacts/frontend-overview.png' });
  await page.getByRole('link', { name: 'Settings' }).click();
  await page.getByRole('radio', { name: 'Light' }).check();
  await page.getByLabel('Language').selectOption('de');
  await expect(
    page.getByRole('heading', { name: 'Einstellungen' }),
  ).toBeVisible();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'light');
  await page.setViewportSize({ width: 640, height: 420 });
  await page.reload();
  await expect(
    page.getByRole('heading', { name: 'Einstellungen' }),
  ).toBeVisible();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'light');
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth),
  ).toBeLessThanOrEqual(640);
  await page.screenshot({ path: '../artifacts/frontend-settings-compact.png' });
  await page.getByLabel('Sprache').selectOption('tr');
  await expect(page.getByRole('heading', { name: 'Ayarlar' })).toBeVisible();
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.getByRole('radio', { name: 'Sistem' }).check();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
});
