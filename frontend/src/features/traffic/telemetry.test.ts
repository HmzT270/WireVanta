import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, renderHook, waitFor } from '@testing-library/react';
import { createElement, type ReactNode } from 'react';
import { describe, expect, it } from 'vitest';
import {
  appendPoint,
  endpoint,
  formatBytes,
  useAdapterRates,
  useTrafficHistory,
  type Adapter,
} from './telemetry';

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
    expect(endpoint('127.0.0.1', 443)).toBe('127.0.0.1:443');
    expect(endpoint(undefined, undefined)).toBe('—');
    expect(endpoint('::1', undefined)).toBe('—');
  });

  it('keeps route changes separate from an explicit adapter preference', () => {
    const point = { at: 1000, down: 2048, up: null };
    useTrafficHistory.setState({ selectedId: '', sampledId: '', points: [] });
    try {
      const { select, sample } = useTrafficHistory.getState();
      sample('default-v4', point);
      expect(useTrafficHistory.getState()).toMatchObject({
        selectedId: '',
        sampledId: 'default-v4',
        points: [point],
      });
      sample('default-v4', { ...point, at: 2000 });
      expect(useTrafficHistory.getState().points).toHaveLength(2);
      select('preferred');
      sample('fallback-v6', { ...point, at: 3000 });
      expect(useTrafficHistory.getState()).toMatchObject({
        selectedId: 'preferred',
        sampledId: 'fallback-v6',
        points: [{ ...point, at: 3000 }],
      });
    } finally {
      useTrafficHistory.setState({ selectedId: '', sampledId: '', points: [] });
    }
  });

  it('distinguishes unavailable from zero and localizes fractional rates', () => {
    expect(formatBytes(undefined, 'en')).toBe('—');
    expect(formatBytes('0', 'en')).toBe('0 B');
    expect(formatBytes(1536, 'de', true)).toBe('1,5 KiB/s');
  });

  it('suggests a sole route entry and keeps an explicit choice across ambiguous and missing routes', async () => {
    const adapter = (id: string, kind: string): Adapter => ({
      id,
      name: id,
      kind,
      up: true,
      downloadBytes: '0',
      uploadBytes: '0',
      linkBitsPerSecond: '1000000',
    });
    const physical = {
      ...adapter('ethernet', 'Ethernet'),
      classification: 'ethernet',
    };
    const tunnel = { ...adapter('tunnel', 'Tunnel'), classification: 'tunnel' };
    const snapshot = {
      observedUtcMs: '1000',
      adapterStatus: 'ready',
      attributionStatus: 'starting',
      connectionStatus: 'ready',
      etwLostEvents: '0',
      queueLostEvents: '0',
      adapters: [physical, { ...tunnel, defaultV6: true }],
      applications: [],
      connections: [],
    };
    const events = new EventTarget();
    Object.defineProperty(window, 'chrome', {
      configurable: true,
      value: {
        webview: Object.assign(events, {
          postMessage(request: Record<string, unknown>) {
            if (request.type !== 'request') return;
            queueMicrotask(() =>
              events.dispatchEvent(
                new MessageEvent('message', {
                  data: {
                    ...request,
                    type: 'response',
                    status: 'ok',
                    payload: snapshot,
                  },
                }),
              ),
            );
          },
        }),
      },
    });
    const cache = new QueryClient();
    const { result, unmount } = renderHook(useAdapterRates, {
      wrapper: ({ children }: { children: ReactNode }) =>
        createElement(QueryClientProvider, { client: cache }, children),
    });
    try {
      await waitFor(() => expect(result.current.current?.id).toBe('tunnel'));
      act(() =>
        cache.setQueryData(['telemetry'], {
          ...snapshot,
          observedUtcMs: '2000',
          adapters: [{ ...physical, defaultV4: true }, tunnel],
        }),
      );
      await waitFor(() => expect(result.current.current?.id).toBe('ethernet'));
      expect(result.current.points).toEqual([
        { at: 2000, down: null, up: null },
      ]);
      act(() =>
        cache.setQueryData(['telemetry'], {
          ...snapshot,
          observedUtcMs: '3000',
          adapters: [
            { ...physical, defaultV4: true },
            { ...tunnel, defaultV6: true },
          ],
        }),
      );
      await waitFor(() => expect(result.current.selectionRequired).toBe(true));
      expect(result.current.current).toBeUndefined();
      expect(result.current.points).toEqual([]);
      act(() => result.current.select('tunnel'));
      expect(result.current.current?.id).toBe('tunnel');
      act(() =>
        cache.setQueryData(['telemetry'], {
          ...snapshot,
          observedUtcMs: '4000',
          adapters: [{ ...physical, defaultV4: true }],
        }),
      );
      await waitFor(() =>
        expect(result.current.selectedUnavailable).toBe(true),
      );
      expect(result.current.current).toBeUndefined();
      act(() => cache.setQueryData(['telemetry'], snapshot));
      await waitFor(() => expect(result.current.current?.id).toBe('tunnel'));
    } finally {
      unmount();
      cache.clear();
      useTrafficHistory.setState({ selectedId: '', sampledId: '', points: [] });
      Reflect.deleteProperty(window, 'chrome');
    }
  });
});
