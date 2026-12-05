import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { z } from 'zod';
import { getHealth, requestNative } from '../../core/bridge';
import { applicationSchema, connectionSchema } from './telemetry';

const pageInfo = z.object({
  observedUtcMs: z.string().regex(/^\d{1,20}$/),
  observedCount: z.number().int().nonnegative().max(16384),
  matchedCount: z.number().int().nonnegative().max(16384),
  truncated: z.boolean(),
  sourceState: z.enum([
    'starting',
    'ready',
    'degraded',
    'disabled',
    'unavailable',
  ]),
  nextCursor: z.string().max(40),
  previousCursor: z.string().max(40),
});
const id = z.string().regex(/^[A-F0-9]{64}$/);
const iconData = z
  .string()
  .max(6000)
  .regex(/^data:image\/bmp;base64,[A-Za-z0-9+/]+={0,2}$/)
  .optional();
const applicationPage = z.object({
  info: pageInfo,
  items: z
    .array(
      z.object({
        id,
        application: applicationSchema,
        iconData,
        metadataVerified: z.boolean(),
        processCount: z.number().int().nonnegative().max(4096),
        processes: z
          .array(
            z.object({
              processId: z.number().int().nonnegative(),
              createdFileTime: z.string().regex(/^\d{1,20}$/),
              downloadBytes: z.string().regex(/^\d{1,20}$/),
              uploadBytes: z.string().regex(/^\d{1,20}$/),
            }),
          )
          .max(16),
      }),
    )
    .max(100),
});
const connectionPage = z.object({
  info: pageInfo,
  items: z
    .array(
      z.object({
        id,
        connection: connectionSchema,
        ownerName: z.string().max(255).optional(),
        iconData,
      }),
    )
    .max(100),
});

export type PageInfo = z.infer<typeof pageInfo>;
export type ApplicationObservation = z.infer<
  typeof applicationPage
>['items'][number];
export type ConnectionObservation = z.infer<
  typeof connectionPage
>['items'][number];

function usePage<T>(
  operation: 'telemetry.applications' | 'telemetry.connections',
  result: z.ZodType<T>,
  filters: {
    search: string;
    sort: string;
    protocol?: string;
    family?: string;
    listenersOnly?: boolean;
  },
) {
  const cache = useQueryClient();
  const health = useQuery({
    queryKey: ['health'],
    queryFn: ({ signal }) => getHealth(signal),
    retry: false,
    staleTime: 4000,
  });
  const enabled =
    health.data?.capabilities.includes('observation-pages') ?? false;
  const [search, setSearch] = useState(filters.search);
  useEffect(() => {
    const scheduled = window.setTimeout(() => setSearch(filters.search), 120);
    return () => window.clearTimeout(scheduled);
  }, [filters.search]);
  const current = { ...filters, search };
  const key = JSON.stringify(current);
  const [position, setPosition] = useState({ key: '', cursor: '' });
  const cursor = position.key === key ? position.cursor : '';
  const query = useQuery({
    queryKey: [operation, key, cursor],
    enabled,
    retry: false,
    gcTime: 0,
    refetchInterval: cursor ? false : 1000,
    queryFn: ({ signal }) =>
      requestNative(operation, result, signal, {
        ...current,
        pageSize: 50,
        cursor,
      }),
  });
  return {
    enabled,
    query,
    go: (target: string) => setPosition({ key, cursor: target }),
    refresh: () => {
      setPosition({ key, cursor: '' });
      void cache.invalidateQueries({ queryKey: [operation] });
    },
  };
}

export function useApplicationPage(search: string, sort: string) {
  return usePage('telemetry.applications', applicationPage, { search, sort });
}

export function useConnectionPage(
  search: string,
  protocol: string,
  family: string,
  sort: string,
  listenersOnly: boolean,
) {
  return usePage('telemetry.connections', connectionPage, {
    search,
    protocol,
    family,
    sort,
    listenersOnly,
  });
}
