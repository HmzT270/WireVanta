import { afterEach, expect, test, vi } from 'vitest';
import { z } from 'zod';
import { getHealth, requestNative, setNativeLocale } from './bridge';

afterEach(() => {
  Reflect.deleteProperty(window, 'chrome');
  vi.useRealTimers();
});

function mockNative() {
  const source = new EventTarget();
  const postMessage = vi.fn<(message: { requestId: string }) => void>();
  Object.defineProperty(window, 'chrome', {
    configurable: true,
    value: {
      webview: {
        addEventListener: source.addEventListener.bind(source),
        removeEventListener: source.removeEventListener.bind(source),
        postMessage,
      },
    },
  });
  return {
    postMessage,
    respond(overrides: Record<string, unknown> = {}) {
      source.dispatchEvent(
        new MessageEvent('message', {
          data: {
            version: 1,
            type: 'response',
            requestId: postMessage.mock.calls[0][0].requestId,
            operation: 'health.get',
            status: 'ok',
            payload: {
              state: 'ready',
              protocolMajor: 1,
              protocolMinor: 0,
              capabilities: ['health'],
            },
            ...overrides,
          },
        }),
      );
    },
  };
}

test('correlates and validates the native health response', async () => {
  const native = mockNative();
  const reading = getHealth();
  native.respond({ requestId: 'different-request', payload: null });
  native.respond({ operation: 'telemetry.get', payload: null });
  native.respond({ version: 2, payload: null });
  native.respond();
  await expect(reading).resolves.toMatchObject({
    state: 'ready',
    protocolMajor: 1,
  });
});

test('reports the absence of the native runtime without fabricating health', async () => {
  await expect(getHealth()).rejects.toThrow('UNAVAILABLE');
});

test('sends the selected locale through the native locale operation', async () => {
  const native = mockNative();
  const changed = setNativeLocale('tr');
  expect(native.postMessage).toHaveBeenCalledWith(
    expect.objectContaining({
      operation: 'desktop.locale',
      payload: { locale: 'tr' },
    }),
  );
  native.respond({ operation: 'desktop.locale', payload: { outcome: 'ok' } });
  await expect(changed).resolves.toEqual({ outcome: 'ok' });
});

test('rejects incompatible payloads and surfaces typed native errors', async () => {
  const incompatible = mockNative();
  const first = getHealth();
  incompatible.respond({ payload: { state: 'ready', protocolMajor: 2 } });
  await expect(first).rejects.toThrow('VERSION_MISMATCH');

  const denied = mockNative();
  const second = getHealth();
  denied.respond({ status: 'error', error: { code: 'PERMISSION_REQUIRED' } });
  await expect(second).rejects.toThrow('PERMISSION_REQUIRED');
});

test('cancels the exact active operation and skips already-aborted calls', async () => {
  const native = mockNative();
  const controller = new AbortController();
  const reading = getHealth(controller.signal);
  const request = native.postMessage.mock.calls[0][0];
  const reason = new Error('Navigation left the view');
  controller.abort(reason);
  await expect(reading).rejects.toBe(reason);
  expect(native.postMessage).toHaveBeenNthCalledWith(2, {
    ...request,
    type: 'cancel',
  });
  await expect(getHealth(controller.signal)).rejects.toBe(reason);
  expect(native.postMessage).toHaveBeenCalledTimes(2);
});

test.each([
  ['firewall.request', 5_500, 123_000],
  ['report.export', 123_000, 903_000],
] as const)(
  'allows user decision time for %s and cancels an unanswered native request',
  async (operation, stillOpen, limit) => {
    vi.useFakeTimers();
    const native = mockNative();
    const pending = requestNative(operation, z.unknown());
    const result = expect(pending).rejects.toThrow('UNAVAILABLE');
    await vi.advanceTimersByTimeAsync(stillOpen);
    expect(native.postMessage).toHaveBeenCalledTimes(1);
    await vi.advanceTimersByTimeAsync(limit - stillOpen);
    await result;
    expect(native.postMessage).toHaveBeenNthCalledWith(2, {
      ...native.postMessage.mock.calls[0][0],
      type: 'cancel',
    });
  },
);
