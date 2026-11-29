import { expect, test } from 'vitest';
import { usageChart } from './history';

test('usage chart distinguishes measured zero from an unmeasured interval', () => {
  const chart = usageChart(
    {
      points: [
        {
          startUtcMs: '900000',
          download: '0',
          upload: '0',
          recordedMinutes: 1,
        },
      ],
      download: '0',
      upload: '0',
      recordedMinutes: 1,
    },
    0,
    1800000,
    900000,
  );
  expect(chart).toEqual([
    { at: 0, down: null, up: null },
    { at: 900000, down: 0, up: 0 },
  ]);
});
