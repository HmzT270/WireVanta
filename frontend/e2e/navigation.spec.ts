import { expect, test } from '@playwright/test';

const windows = [
  { width: 1920, height: 1080 },
  { width: 960, height: 720 },
  { width: 640, height: 420 },
  { width: 1280, height: 720 },
  { width: 2560, height: 1440 },
  { width: 3840, height: 2160 },
];
const scenarios = (['en', 'de', 'tr'] as const).flatMap((language, index) =>
  (['dark', 'light', 'system'] as const).map((theme, offset) => ({
    language,
    theme,
    ...windows[(index * 3 + offset) % windows.length],
    colorScheme: index % 2 === 0 ? ('light' as const) : ('dark' as const),
  })),
);

for (const scenario of scenarios) {
  test(`opens every route in ${scenario.language}/${scenario.theme} at ${scenario.width}px`, async ({
    page,
  }) => {
    const { language, theme, width, height, colorScheme } = scenario;
    await page.setViewportSize({ width, height });
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    await page.addInitScript(
      (preferences) =>
        window.localStorage.setItem(
          'wirevanta.preferences',
          JSON.stringify(preferences),
        ),
      { language, theme },
    );
    await page.goto('/');
    await expect(page.locator('html')).toHaveAttribute('lang', language);
    await expect(page.locator('html')).toHaveAttribute(
      'data-theme',
      theme === 'system' ? colorScheme : theme,
    );
    const navigation = page.getByRole('navigation');
    const links = navigation.getByRole('link');
    await expect(links).toHaveCount(17);
    for (const link of await links.all()) {
      const label = await link.getAttribute('aria-label');
      if (!label)
        throw new Error('Navigation item is missing an accessible name.');
      // Narrator reads a title on the link itself as a second copy of the name.
      await expect(link).not.toHaveAttribute('title');
      await expect(link.getByTitle(label, { exact: true })).toHaveCount(1);
      await link.click();
      await expect(link).toHaveAttribute('aria-current', 'page');
      await expect(
        page.getByRole('heading', { level: 1, name: label }),
      ).toBeVisible();
      // A screen reader announces the opened page from the focused region.
      await expect(
        page.getByRole('main', { name: label, exact: true }),
      ).toBeFocused();
      await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
      expect(
        await navigation.first().evaluate((element) => element.scrollWidth),
      ).toBeLessThanOrEqual(
        await navigation.first().evaluate((element) => element.clientWidth),
      );
      expect(
        await page.evaluate(() => document.documentElement.scrollWidth),
        label,
      ).toBeLessThanOrEqual(width);
    }
    const opposite = colorScheme === 'dark' ? 'light' : 'dark';
    await page.emulateMedia({ colorScheme: opposite });
    await expect(page.locator('html')).toHaveAttribute(
      'data-theme',
      theme === 'system' ? opposite : theme,
    );
  });
}

test('moves focus to the opened page from a link inside a page', async ({
  page,
}) => {
  await page.goto('/');
  const main = page.getByRole('main');
  await main.getByRole('link', { name: 'Connections', exact: true }).click();
  await expect(
    page.getByRole('main', { name: 'Connections', exact: true }),
  ).toBeFocused();
  await expect(
    page.getByRole('heading', { level: 1, name: 'Connections' }),
  ).toBeVisible();
});
