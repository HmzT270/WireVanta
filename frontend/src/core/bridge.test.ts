import { afterEach, expect, test } from 'vitest';
import { getHealth } from './bridge';

afterEach(() => {
  Reflect.deleteProperty(window, 'chrome');
});

test('correlates and validates the native health response', async () => {
  const source = new EventTarget();
  Object.defineProperty(window, 'chrome', {
    configurable: true,
    value: {
      webview: {
        addEventListener: source.addEventListener.bind(source),
        removeEventListener: source.removeEventListener.bind(source),
        postMessage({ requestId }: { requestId: string }) {
          source.dispatchEvent(
            new MessageEvent('message', {
              data: {
                version: 1,
                type: 'response',
                requestId,
                operation: 'health.get',
                status: 'ok',
                payload: {
                  state: 'ready',
                  protocolMajor: 1,
                  protocolMinor: 0,
                  capabilities: ['health'],
                },
              },
            }),
          );
        },
      },
    },
  });
  await expect(getHealth()).resolves.toMatchObject({
    state: 'ready',
    protocolMajor: 1,
  });
});

test('reports the absence of the native runtime without fabricating health', async () => {
  await expect(getHealth()).rejects.toThrow('UNAVAILABLE');
});
