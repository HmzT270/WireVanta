import { expect, test } from 'vitest';
import de from './locales/de.json';
import en from './locales/en.json';
import tr from './locales/tr.json';

test('German and Turkish contain every English UI message', () => {
  const keys = (locale: Record<string, string | Record<string, string>>) =>
    Object.entries(locale).flatMap(([key, value]) =>
      typeof value === 'string'
        ? [[key, value]]
        : Object.entries(value).map(([child, text]) => [
            `${key}.${child}`,
            text,
          ]),
    );
  const expected = keys(en)
    .map(([key]) => key)
    .sort();
  for (const locale of [de, tr]) {
    expect(
      keys(locale)
        .map(([key]) => key)
        .sort(),
    ).toEqual(expected);
    expect(
      keys(locale).every(
        ([, value]) => value !== undefined && value.trim().length > 0,
      ),
    ).toBe(true);
  }
});
