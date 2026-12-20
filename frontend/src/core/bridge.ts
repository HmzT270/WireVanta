import { z } from 'zod';

const healthSnapshot = z.object({
  state: z.enum(['starting', 'ready', 'degraded', 'stopped']),
  protocolMajor: z.literal(1),
  protocolMinor: z.number().int().nonnegative(),
  capabilities: z.array(z.string()),
});
const localeResult = z.object({ outcome: z.string() });

const reply = z.object({
  version: z.literal(1),
  type: z.literal('response'),
  requestId: z.string(),
  operation: z.enum([
    'health.get',
    'telemetry.get',
    'telemetry.applications',
    'telemetry.connections',
    'network.get',
    'network.neighbors',
    'firewall.get',
    'firewall.request',
    'security.get',
    'history.series',
    'history.query',
    'quota.get',
    'quota.save',
    'diagnostics.get',
    'diagnostics.run',
    'report.export',
    'notifications.get',
    'notifications.read',
    'notifications.popup',
    'analytics.anomalies',
    'analytics.feedback',
    'desktop.get',
    'desktop.save',
    'desktop.locale',
    'desktop.readers',
    'desktop.readers.request',
  ]),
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
  return requestNative('health.get', healthSnapshot, signal);
}

export function setNativeLocale(locale: string) {
  return requestNative('desktop.locale', localeResult, undefined, { locale });
}

export function requestNative<T>(
  operation: z.infer<typeof reply>['operation'],
  schema: z.ZodType<T>,
  signal?: AbortSignal,
  payload: Record<string, unknown> = {},
): Promise<T> {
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
      operation,
      timestampUtcMs: Date.now(),
      payload,
    };
    function clean() {
      clearTimeout(timer);
      webview?.removeEventListener('message', receive);
      signal?.removeEventListener('abort', abort);
    }
    function receive(event: { data: unknown }) {
      const parsed = reply.safeParse(event.data);
      if (
        !parsed.success ||
        parsed.data.requestId !== requestId ||
        parsed.data.operation !== operation
      )
        return;
      clean();
      if (parsed.data.status === 'error') {
        reject(new Error(parsed.data.error?.code ?? 'UNAVAILABLE'));
        return;
      }
      const data = schema.safeParse(parsed.data.payload);
      if (data.success) resolve(data.data);
      else reject(new Error('VERSION_MISMATCH'));
    }
    function abort() {
      clean();
      webview?.postMessage({ ...message, type: 'cancel' });
      reject(signal?.reason ?? new DOMException('Aborted', 'AbortError'));
    }

    const timer = setTimeout(
      () => {
        clean();
        webview.postMessage({ ...message, type: 'cancel' });
        reject(new Error('UNAVAILABLE'));
      },
      operation === 'report.export'
        ? 903000
        : operation === 'firewall.request' ||
            operation === 'desktop.readers.request'
          ? 123000
          : 5500,
    );
    webview.addEventListener('message', receive);
    signal?.addEventListener('abort', abort, { once: true });
    webview.postMessage(message);
  });
}
