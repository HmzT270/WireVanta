import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { renderHook, waitFor } from '@testing-library/react';
import { createElement, type ReactNode } from 'react';
import { expect, test } from 'vitest';
import {
  includesOpenBucket,
  usageChart,
  useQuota,
  useUsageSeries,
  useUsageWindow,
} from './history';

test('usage chart distinguishes measured zero from an unmeasured interval', () => {
  const window = {
    points: [
      { startUtcMs: '0', download: '0', upload: '0', recordedMinutes: 0 },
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
  };
  const chart = usageChart(window, 0, 2700000, 900000);
  expect(chart).toEqual([
    { at: 0, down: null, up: null },
    { at: 900000, down: 0, up: 0 },
    { at: 1800000, down: null, up: null },
  ]);
  expect(includesOpenBucket(window, 0, 15)).toBe(false);
  expect(includesOpenBucket(window, 900000, 15)).toBe(true);
  expect(includesOpenBucket(window, 1800000, 15)).toBe(false);
});

test('requests the exact UTC window and keeps missing quota usage unknown', async () => {
  const events = new EventTarget();
  const requests: { operation: string; payload: unknown }[] = [];
  Object.defineProperty(window, 'chrome', {
    configurable: true,
    value: {
      webview: Object.assign(events, {
        postMessage(request: {
          type: string;
          operation: string;
          payload: unknown;
        }) {
          if (request.type !== 'request') return;
          requests.push(request);
          const payload =
            request.operation === 'history.query'
              ? { points: [], download: '0', upload: '0', recordedMinutes: 0 }
              : request.operation === 'history.series'
                ? { series: [{ key: 'local-adapter', label: 'Ethernet' }] }
                : { thresholds: [] };
          queueMicrotask(() =>
            events.dispatchEvent(
              new MessageEvent('message', {
                data: { ...request, type: 'response', status: 'ok', payload },
              }),
            ),
          );
        },
      }),
    },
  });
  const cache = new QueryClient();
  const { result, rerender, unmount } = renderHook(
    (key: string) => ({
      series: useUsageSeries('adapter'),
      usage: useUsageWindow('adapter', key, 0, 900_000, 15),
      quota: useQuota(),
    }),
    {
      initialProps: '',
      wrapper: ({ children }: { children: ReactNode }) =>
        createElement(QueryClientProvider, { client: cache }, children),
    },
  );

  try {
    await waitFor(() =>
      expect(result.current.series.data?.series[0]?.key).toBe('local-adapter'),
    );
    expect(
      requests.some(({ operation }) => operation === 'history.query'),
    ).toBe(false);
    rerender('local-adapter');
    await waitFor(() =>
      expect(result.current.usage.data?.recordedMinutes).toBe(0),
    );
    expect(requests).toContainEqual(
      expect.objectContaining({
        operation: 'history.query',
        payload: {
          category: 'adapter',
          key: 'local-adapter',
          fromUtcMs: '0',
          toUtcMs: '900000',
          grainMinutes: 15,
        },
      }),
    );
    expect(result.current.quota.data).toEqual({ thresholds: [] });
    expect(result.current.quota.data?.usedBytes).toBeUndefined();
  } finally {
    unmount();
    cache.clear();
    Reflect.deleteProperty(window, 'chrome');
  }
});
