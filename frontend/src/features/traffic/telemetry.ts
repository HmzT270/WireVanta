import { useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { z } from 'zod';
import { create } from 'zustand';
import { requestNative } from '../../core/bridge';

const decimal = z.string().regex(/^\d{1,20}$/);
const status = z.enum([
  'starting',
  'ready',
  'unavailable',
  'disabled',
  'degraded',
]);
const adapter = z.object({
  id: z.string(),
  name: z.string(),
  kind: z.string(),
  classification: z.string().optional(),
  defaultV4: z.boolean().optional(),
  defaultV6: z.boolean().optional(),
  up: z.boolean(),
  downloadBytes: decimal,
  uploadBytes: decimal,
  linkBitsPerSecond: decimal,
  downloadPerSecond: z.number().nonnegative().optional(),
  uploadPerSecond: z.number().nonnegative().optional(),
});
export const applicationSchema = z.object({
  processId: z.number().int().nonnegative(),
  name: z.string(),
  downloadBytes: decimal,
  uploadBytes: decimal,
});
export const connectionSchema = z.object({
  processId: z.number().int().nonnegative(),
  protocol: z.enum(['TCP', 'UDP']),
  localAddress: z.string(),
  localPort: z.number().int().min(0).max(65535),
  remoteAddress: z.string().optional(),
  remotePort: z.number().int().min(0).max(65535).optional(),
  state: z.string().optional(),
});
const snapshot = z.object({
  observedUtcMs: decimal,
  adapterStatus: status,
  attributionStatus: status,
  connectionStatus: status,
  adapters: z.array(adapter).max(256),
  applications: z.array(applicationSchema).max(100),
  connections: z.array(connectionSchema).max(200),
  etwLostEvents: decimal,
  queueLostEvents: decimal,
  persistenceLostBuckets: decimal.optional(),
});
export type Adapter = z.infer<typeof adapter>;
export type Application = z.infer<typeof applicationSchema>;
export type Connection = z.infer<typeof connectionSchema>;

export interface Point {
  at: number;
  down: number | null;
  up: number | null;
}

export function appendPoint(points: Point[], point: Point): Point[] {
  if (points.at(-1)?.at === point.at) return points;
  return [...points.slice(-899), point];
}

interface TrafficHistory {
  selectedId: string;
  sampledId: string;
  points: Point[];
  select: (id: string) => void;
  sample: (id: string, point: Point) => void;
}

export const useTrafficHistory = create<TrafficHistory>((set) => ({
  selectedId: '',
  sampledId: '',
  points: [],
  select: (id) =>
    set((current) =>
      current.selectedId === id ? current : { selectedId: id },
    ),
  sample: (id, point) =>
    set((current) => {
      const points = appendPoint(
        current.sampledId === id ? current.points : [],
        point,
      );
      return points === current.points ? current : { sampledId: id, points };
    }),
}));

export function useTelemetry() {
  return useQuery({
    queryKey: ['telemetry'],
    queryFn: ({ signal }) => requestNative('telemetry.get', snapshot, signal),
    retry: false,
    refetchInterval: 1000,
    staleTime: 1000,
  });
}

export function useAdapterRates() {
  const query = useTelemetry();
  const { selectedId, sampledId, select, sample, points } = useTrafficHistory();
  const adapters = query.data?.adapters ?? [];
  const routeAdapters = adapters.filter(
    (row) => row.up && (row.defaultV4 || row.defaultV6),
  );
  const current = selectedId
    ? adapters.find((row) => row.id === selectedId)
    : routeAdapters.length === 1
      ? routeAdapters[0]
      : routeAdapters.length === 0
        ? (adapters.find(
            (row) =>
              row.up &&
              ['ethernet', 'wifi', 'physical'].includes(
                row.classification ?? '',
              ),
          ) ?? adapters.find((row) => row.up && row.kind !== 'Loopback'))
        : undefined;
  useEffect(() => {
    const at = Number(query.data?.observedUtcMs);
    if (current && at > 0 && !query.isError) {
      sample(current.id, {
        at,
        down: current.downloadPerSecond ?? null,
        up: current.uploadPerSecond ?? null,
      });
    }
  }, [current, query.data, query.isError, sample]);
  return {
    query,
    adapters,
    current,
    selectionRequired: !current && routeAdapters.length > 1 && !selectedId,
    selectedUnavailable: Boolean(selectedId && !current),
    select,
    points: current?.id === sampledId ? points : [],
  };
}

export function formatBytes(
  raw: string | number | undefined,
  locale: string,
  rate = false,
): string {
  if (raw === undefined) return '—';
  const units = ['B', 'KiB', 'MiB', 'GiB', 'TiB', 'PiB', 'EiB'];
  let value = Number(raw);
  let index = 0;
  while (value >= 1024 && index < units.length - 1) {
    value /= 1024;
    index++;
  }
  const amount = new Intl.NumberFormat(locale, {
    maximumFractionDigits: index === 0 ? 0 : 1,
  }).format(value);
  return `${amount} ${units[index]}${rate ? '/s' : ''}`;
}

export function endpoint(
  address: string | undefined,
  port: number | undefined,
): string {
  if (!address || port === undefined) return '—';
  return `${address.includes(':') ? `[${address}]` : address}:${port}`;
}
