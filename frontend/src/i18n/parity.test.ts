import { expect, test } from 'vitest';
import de from './locales/de.json';
import en from './locales/en.json';
import tr from './locales/tr.json';

test('German and Turkish contain every English UI message', () => {
  const expected = Object.keys(en).sort();
  for (const locale of [de, tr]) {
    expect(Object.keys(locale).sort()).toEqual(expected);
    expect(
      Object.values(locale).every((value) => value.trim().length > 0),
    ).toBe(true);
  }
});
