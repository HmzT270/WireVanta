import { describe, expect, it } from 'vitest';
import { relativeAxis, relativeLabel } from './RateChart';

describe('live rate chart axis', () => {
  it('uses aligned relative ticks that end at the newest sample', () => {
    expect(relativeAxis(59.987, 8)).toEqual({ min: -60, max: 0, interval: 10 });
    expect(relativeAxis(59.987, 4)).toEqual({ min: -60, max: 0, interval: 15 });
    expect(relativeAxis(300, 6)).toEqual({ min: -300, max: 0, interval: 60 });
    expect(relativeAxis(0, 8)).toEqual({ min: -30, max: 0, interval: 5 });
  });

  it('keeps the label set bounded over a whole day of one-second updates', () => {
    const labels = new Set<string>();
    for (const locale of ['tr', 'en', 'de']) {
      const format = new Intl.RelativeTimeFormat(locale, {
        numeric: 'auto',
        style: 'narrow',
      });
      for (let second = 0; second < 86_400; second += 1) {
        const span = Math.min(second, 900) + (second % 1000) / 1000;
        for (const ticks of [2, 5, 8]) {
          const axis = relativeAxis(span, ticks);
          for (let value = axis.min; value <= axis.max; value += axis.interval)
            labels.add(`${locale}:${relativeLabel(value, format)}`);
        }
      }
    }
    // A day of clock labels would add tens of thousands of distinct strings.
    expect(labels.size).toBeLessThan(400);
  });

  it('formats seconds, whole minutes and now in the user locale', () => {
    const tr = new Intl.RelativeTimeFormat('tr', {
      numeric: 'auto',
      style: 'narrow',
    });
    const en = new Intl.RelativeTimeFormat('en', {
      numeric: 'auto',
      style: 'narrow',
    });
    expect(relativeLabel(0, tr)).toBe('şimdi');
    expect(relativeLabel(-0.4, en)).toBe('now');
    expect(relativeLabel(-15, en)).toBe('15s ago');
    expect(relativeLabel(-120, en)).toBe('2m ago');
    expect(relativeLabel(-90, en)).toBe('90s ago');
  });
});
