import { describe, expect, it } from 'vitest';
import { appendPoint, endpoint } from './telemetry';

describe('live telemetry', () => {
  it('keeps 900 samples and ignores duplicate timestamps', () => {
    const samples = Array.from({ length: 901 }, (_, at) => ({
      at,
      down: null,
      up: 25,
    }));
    const bounded = samples.reduce<ReturnType<typeof appendPoint>>(
      appendPoint,
      [],
    );
    expect(bounded).toHaveLength(900);
    expect(bounded[0]?.at).toBe(1);
    expect(appendPoint(bounded, samples[900]!)).toBe(bounded);
  });

  it('keeps IPv6 ports unambiguous and represents absent UDP peers', () => {
    expect(endpoint('::1', 443)).toBe('[::1]:443');
    expect(endpoint(undefined, undefined)).toBe('—');
  });
});
