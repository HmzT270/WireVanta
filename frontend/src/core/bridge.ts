import { z } from 'zod';

const healthSnapshot = z.object({
  state: z.enum(['starting', 'ready', 'degraded', 'stopped']),
  protocolMajor: z.literal(1),
  protocolMinor: z.number().int().nonnegative(),
  capabilities: z.array(z.string()),
});

const reply = z.object({
  version: z.literal(1),
  type: z.literal('response'),
  requestId: z.string(),
  operation: z.literal('health.get'),
  status: z.enum(['ok', 'error']),
  payload: z.unknown(),
  error: z.object({ code: z.string() }).nullish(),
});

export type HealthSnapshot = z.infer<typeof healthSnapshot>;
type Listener = (event: { data: unknown }) => void;
interface WebViewBridge {
  postMessage(message: unknown): void;
  addEventListener(type: 'message', listener: Listener): void;
  removeEventListener(type: 'message', listener: Listener): void;
}

export function getHealth(signal?: AbortSignal): Promise<HealthSnapshot> {
  const webview = (window as Window & { chrome?: { webview?: WebViewBridge } })
    .chrome?.webview;
  if (!webview) return Promise.reject(new Error('UNAVAILABLE'));
  if (signal?.aborted) return Promise.reject(signal.reason);

  return new Promise((resolve, reject) => {
    const requestId = crypto.randomUUID();
    const message = {
      version: 1,
      type: 'request',
      requestId,
      operation: 'health.get',
      timestampUtcMs: Date.now(),
      payload: {},
    };
    function clean() {
      clearTimeout(timer);
      webview?.removeEventListener('message', receive);
      signal?.removeEventListener('abort', abort);
    }
    function receive(event: { data: unknown }) {
      const parsed = reply.safeParse(event.data);
      if (!parsed.success || parsed.data.requestId !== requestId) return;
      clean();
      if (parsed.data.status === 'error') {
        reject(new Error(parsed.data.error?.code ?? 'UNAVAILABLE'));
        return;
      }
      const health = healthSnapshot.safeParse(parsed.data.payload);
      if (health.success) resolve(health.data);
      else reject(new Error('VERSION_MISMATCH'));
    }
    function abort() {
      clean();
      webview?.postMessage({ ...message, type: 'cancel' });
      reject(signal?.reason ?? new DOMException('Aborted', 'AbortError'));
    }

    const timer = setTimeout(() => {
      clean();
      reject(new Error('UNAVAILABLE'));
    }, 5500);
    webview.addEventListener('message', receive);
    signal?.addEventListener('abort', abort, { once: true });
    webview.postMessage(message);
  });
}
