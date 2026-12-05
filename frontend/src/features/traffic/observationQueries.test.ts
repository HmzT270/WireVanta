import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, renderHook, waitFor } from '@testing-library/react';
import { createElement, type ReactNode } from 'react';
import { expect, it } from 'vitest';
import { useApplicationPage, useConnectionPage } from './observationQueries';

it('binds page cursors to filters, refreshes the first page, and respects backend capability', async () => {
  const previousChrome = Object.getOwnPropertyDescriptor(window, 'chrome');
  const transport = new EventTarget();
  const calls: Array<Record<string, unknown>> = [];
  let advertised = false;
  Object.defineProperty(window, 'chrome', {
    configurable: true,
    value: {
      webview: Object.assign(transport, {
        postMessage(request: {
          type: string;
          operation: string;
          payload: Record<string, unknown>;
        }) {
          if (request.type !== 'request') return;
          if (request.operation !== 'health.get') calls.push(request.payload);
          const payload =
            request.operation === 'health.get'
              ? {
                  state: 'ready',
                  protocolMajor: 1,
                  protocolMinor: 12,
                  capabilities: advertised ? ['observation-pages'] : [],
                }
              : {
                  info: {
                    observedUtcMs: '1000',
                    observedCount: 60,
                    matchedCount: 60,
                    truncated: false,
                    sourceState: 'ready',
                    nextCursor: 'window.50',
                    previousCursor: '',
                  },
                  items: [],
                };
          queueMicrotask(() =>
            transport.dispatchEvent(
              new MessageEvent('message', {
                data: {
                  ...request,
                  type: 'response',
                  status: 'ok',
                  payload,
                },
              }),
            ),
          );
        },
      }),
    },
  });
  const cache = new QueryClient();
  try {
    const view = renderHook(
      ({ search }) => ({
        apps: useApplicationPage(search, 'traffic'),
        connections: useConnectionPage(search, 'TCP', '6', 'pid', true),
      }),
      {
        initialProps: { search: '' },
        wrapper: ({ children }: { children: ReactNode }) =>
          createElement(QueryClientProvider, { client: cache }, children),
      },
    );
    await waitFor(() =>
      expect(cache.getQueryState(['health'])?.status).toBe('success'),
    );
    expect(view.result.current.apps.enabled).toBe(false);
    expect(calls).toEqual([]);
    advertised = true;
    await act(() => cache.invalidateQueries({ queryKey: ['health'] }));
    await waitFor(() =>
      expect(view.result.current.apps.query.data?.info.observedCount).toBe(60),
    );
    await waitFor(() =>
      expect(view.result.current.connections.query.isSuccess).toBe(true),
    );
    expect(calls).toContainEqual({
      search: '',
      sort: 'pid',
      protocol: 'TCP',
      family: '6',
      listenersOnly: true,
      pageSize: 50,
      cursor: '',
    });
    act(() => view.result.current.apps.go('window.50'));
    await waitFor(() =>
      expect(calls.at(-1)).toMatchObject({ cursor: 'window.50', search: '' }),
    );
    view.rerender({ search: 'sender' });
    await waitFor(() =>
      expect(calls).toContainEqual({
        sort: 'traffic',
        search: 'sender',
        cursor: '',
        pageSize: 50,
      }),
    );
    const before = calls.filter(
      (call) => call.sort === 'traffic' && call.search === 'sender',
    ).length;
    act(() => view.result.current.apps.refresh());
    await waitFor(() =>
      expect(
        calls.filter(
          (call) => call.sort === 'traffic' && call.search === 'sender',
        ).length,
      ).toBeGreaterThan(before),
    );
    view.unmount();
  } finally {
    cache.clear();
    if (previousChrome) Object.defineProperty(window, 'chrome', previousChrome);
    else Reflect.deleteProperty(window, 'chrome');
  }
});
