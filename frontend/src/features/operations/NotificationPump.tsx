import { useQuery } from '@tanstack/react-query';
import { useEffect, useRef } from 'react';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';
import { usePreferences } from '../../core/preferences';

const result = z.object({ outcome: z.string() });
const notice = z.object({
  id: z.string().regex(/^[0-9A-F]{64}$/),
  observedUtcMs: z.string(),
  code: z.string(),
  kind: z.enum(['quota', 'outage', 'firewall', 'anomaly']),
  read: z.boolean(),
});
const inbox = z.object({ events: z.array(notice).max(50) });

export function useNotifications(enabled: boolean) {
  return useQuery({
    queryKey: ['notifications'],
    enabled,
    queryFn: ({ signal }) => requestNative('notifications.get', inbox, signal),
    refetchInterval: 10000,
    retry: false,
  });
}

export function NotificationPump() {
  const enabled = usePreferences((state) => state.nativeAlerts);
  const notifications = useNotifications(enabled);
  const handled = useRef<string | undefined>(undefined);
  const latest = notifications.data?.events.find((event) => !event.read);
  useEffect(() => {
    if (
      !enabled ||
      !latest ||
      handled.current === latest.id ||
      Date.now() - Number(latest.observedUtcMs) > 120000
    )
      return;
    handled.current = latest.id;
    void requestNative('notifications.popup', result, undefined, {
      id: latest.id,
    }).catch(() => undefined);
  }, [enabled, latest]);
  return null;
}
