import { useQuery } from '@tanstack/react-query';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';

export const decimal = z.string().regex(/^\d{1,19}$/);
const seriesSchema = z.object({
  series: z.array(z.object({ key: z.string(), label: z.string() })).max(200),
});
const windowSchema = z.object({
  points: z
    .array(
      z.object({
        startUtcMs: decimal,
        download: decimal,
        upload: decimal,
        recordedMinutes: z.number().int().nonnegative(),
      }),
    )
    .max(200),
  download: decimal,
  upload: decimal,
  recordedMinutes: z.number().int().nonnegative(),
});
export const quotaPolicy = z.object({
  adapterId: z.string().min(1).max(128),
  limitBytes: decimal,
  schedule: z.enum(['daily', 'weekly', 'monthly', 'custom']),
  billDay: z.number().int().min(1).max(31),
  timeZone: z.string().min(1).max(80),
  customStartUtcMs: decimal,
  customEndUtcMs: decimal,
  revision: decimal,
});
export const quotaSchema = z.object({
  policy: quotaPolicy.nullish(),
  periodStartUtcMs: decimal.optional(),
  periodEndUtcMs: decimal.optional(),
  usedBytes: decimal.optional(),
  projectedBytes: decimal.optional(),
  thresholds: z.array(z.number().int().min(1).max(100)),
});
export type QuotaPolicy = z.infer<typeof quotaPolicy>;
export type QuotaInfo = z.infer<typeof quotaSchema>;
export type UsageWindow = z.infer<typeof windowSchema>;
export type UsageCategory = 'adapter' | 'application';

export function usageSeriesLabel(
  series: { key: string; label: string },
  category: UsageCategory,
  t: (key: string) => string,
) {
  if (category === 'adapter') return series.label;
  if (series.key === 'image:unverified') return t('unknownProcess');
  if (series.key === 'Unknown')
    return `${t('unknownProcess')} · ${t('legacyUsageSeries')}`;
  if (series.key.startsWith('image:'))
    return `${series.label} · ${series.key.slice(6, 14)}`;
  return `${series.label} · ${t('legacyUsageSeries')}`;
}

export const usageRanges = {
  day: [1, 15],
  week: [7, 60],
  month: [30, 1440],
  year: [180, 1440],
} as const;
export type UsageRange = keyof typeof usageRanges;

export function usageInterval(sampledAt: number, range: UsageRange) {
  const [days, grainMinutes] = usageRanges[range];
  const size = days * 86_400_000;
  const quarter = 900_000;
  const to = Math.ceil(sampledAt / quarter) * quarter;
  const closedTo = Math.floor(sampledAt / quarter) * quarter;
  return {
    from: to - size,
    to,
    closedTo,
    closedFrom: closedTo - size,
    size,
    grainMinutes,
  };
}

export function includesOpenBucket(
  window: UsageWindow | undefined,
  sampledAt: number,
  grainMinutes: number,
): boolean {
  return (
    window?.points.some(({ startUtcMs, recordedMinutes }) => {
      const start = Number(startUtcMs);
      return (
        recordedMinutes > 0 &&
        start <= sampledAt &&
        start + grainMinutes * 60_000 > sampledAt
      );
    }) ?? false
  );
}

export function useUsageSeries(category: UsageCategory) {
  return useQuery({
    queryKey: ['history', 'series', category],
    queryFn: ({ signal }) =>
      requestNative('history.series', seriesSchema, signal, { category }),
    refetchInterval: 15000,
    retry: false,
  });
}

export function useUsageWindow(
  category: UsageCategory,
  key: string,
  from: number,
  to: number,
  grainMinutes: number,
) {
  return useQuery({
    queryKey: ['history', 'window', category, key, from, to, grainMinutes],
    enabled: key.length > 0,
    retry: false,
    queryFn: ({ signal }) =>
      requestNative('history.query', windowSchema, signal, {
        category,
        key,
        fromUtcMs: String(from),
        toUtcMs: String(to),
        grainMinutes,
      }),
  });
}

export function useQuota() {
  return useQuery({
    queryKey: ['quota'],
    queryFn: ({ signal }) => requestNative('quota.get', quotaSchema, signal),
    refetchInterval: 10000,
    retry: false,
  });
}

export function usageChart(
  window: UsageWindow,
  from: number,
  to: number,
  grainMs: number,
) {
  const data = new Map(
    window.points
      .filter((point) => point.recordedMinutes > 0)
      .map((point) => [Number(point.startUtcMs), point]),
  );
  const points = [];
  for (let at = Math.floor(from / grainMs) * grainMs; at < to; at += grainMs) {
    const point = data.get(at);
    points.push({
      at,
      down: point ? Number(point.download) : null,
      up: point ? Number(point.upload) : null,
    });
  }
  return points;
}
