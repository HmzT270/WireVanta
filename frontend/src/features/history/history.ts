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
    window.points.map((point) => [Number(point.startUtcMs), point]),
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
