import { init } from 'echarts/core';
import { afterAll, beforeAll, describe, expect, it, vi } from 'vitest';
import { relativeAxis, relativeLabel, valueAxis } from './RateChart';
import { formatBytes } from './telemetry';

// Draws the production value axis with the real chart engine and reads its labels back.
function axisLabels(
  values: number[],
  format: (value: number) => string,
  { latency = false, height = 260 } = {},
) {
  const chart = init(null, undefined, {
    renderer: 'svg',
    ssr: true,
    width: 640,
    height,
  });
  chart.setOption({
    animation: false,
    grid: { left: 76, right: 12, top: 12, bottom: 27 },
    xAxis: { type: 'value', show: false },
    yAxis: { ...valueAxis(latency), axisLabel: { formatter: format } },
    series: [{ type: 'line', data: values.map((value, at) => [at, value]) }],
  });
  const svg = new DOMParser().parseFromString(
    chart.renderToSVGString(),
    'image/svg+xml',
  );
  chart.dispose();
  return [...svg.querySelectorAll('text')].map((text) => text.textContent);
}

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
      // Every second is checked. An axis that was already labelled adds no new strings.
      const drawn = new Set<string>();
      for (let second = 0; second < 86_400; second += 1) {
        const span = Math.min(second, 900) + (second % 1000) / 1000;
        for (const ticks of [2, 5, 8]) {
          const axis = relativeAxis(span, ticks);
          const key = `${axis.min}:${axis.interval}`;
          if (drawn.has(key)) continue;
          drawn.add(key);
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

describe('value axis labels', () => {
  // jsdom has no canvas. The engine then measures text with its built-in width table.
  beforeAll(() => {
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null);
  });
  afterAll(() => vi.restoreAllMocks());

  const rate = (locale: string) => (value: number) =>
    formatBytes(value, locale, true);

  it('shows only 0 and 1 B/s without traffic', () => {
    expect(axisLabels([0, 0, 0], rate('en'))).toEqual(['0 B/s', '1 B/s']);
  });

  it('counts whole bytes for very low traffic', () => {
    expect(axisLabels([0, 1], rate('en'))).toEqual(['0 B/s', '1 B/s']);
    expect(axisLabels([0, 2], rate('en'))).toEqual(['0 B/s', '1 B/s', '2 B/s']);
  });

  it('never repeats a label across scales, unit changes, sizes and locales', () => {
    const peaks = [0, 0.2, 1, 2, 3, 4, 5, 7, 10, 64, 100, 999];
    for (let unit = 1024; unit <= 1024 ** 4; unit *= 1024)
      peaks.push(
        unit - 1,
        unit,
        unit + 1,
        unit * 1.05,
        unit * 1.5,
        unit * 2.5,
        unit * 25,
        unit * 468,
        unit * 1000,
        unit * 1023,
      );
    for (const locale of ['tr', 'en', 'de'])
      for (const height of [120, 260, 900])
        for (const peak of peaks) {
          const labels = axisLabels([0, peak / 3, peak], rate(locale), {
            height,
          });
          expect(labels.length, `${locale} ${peak}`).toBeGreaterThan(1);
          expect(new Set(labels).size, `${locale} ${peak}: ${labels}`).toBe(
            labels.length,
          );
        }
  });

  it('keeps sub-millisecond latency labels distinct', () => {
    const number = new Intl.NumberFormat('en', { maximumFractionDigits: 1 });
    for (const peak of [0, 0.05, 0.1, 0.2, 0.4, 1, 3, 12.5, 250, 5000]) {
      const labels = axisLabels([0, peak], (v) => `${number.format(v)} ms`, {
        latency: true,
      });
      expect(new Set(labels).size, `${peak}: ${labels}`).toBe(labels.length);
    }
  });
});
