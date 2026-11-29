import { useMutation, useQuery } from '@tanstack/react-query';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';
import { usePreferences } from '../../core/preferences';
import { DataTable } from '../../shared/ui/DataTable';
import {
  useUsageSeries,
  useUsageWindow,
  type UsageCategory,
} from '../history/history';
import { formatBytes } from '../traffic/telemetry';

const result = z.object({ outcome: z.string() });
const status = z.enum([
  'ready',
  'missing',
  'timeout',
  'unreachable',
  'unavailable',
  'skipped',
]);
const diagnostic = z.object({
  id: z.string(),
  observedUtcMs: z.string(),
  adapter: status,
  gateway: status,
  dns: status,
  roundTripMs: z.string().optional(),
});
const diagnosticLog = z.object({ runs: z.array(diagnostic).max(20) });
const notice = z.object({
  id: z.string().regex(/^[0-9A-F]{64}$/),
  observedUtcMs: z.string(),
  code: z.string(),
  kind: z.enum(['quota', 'outage', 'firewall', 'anomaly']),
  read: z.boolean(),
});
const inbox = z.object({ events: z.array(notice).max(50) });

export function DiagnosticsPage() {
  const { t, i18n } = useTranslation();
  const [external, allow] = useState(false);
  const [host, setHost] = useState('');
  const query = useQuery({
    queryKey: ['diagnostics'],
    queryFn: ({ signal }) =>
      requestNative('diagnostics.get', diagnosticLog, signal),
    retry: false,
  });
  const run = useMutation({
    mutationFn: () =>
      requestNative('diagnostics.run', diagnostic, undefined, {
        allowExternal: external,
        externalHost: external ? host.trim() : '',
      }),
    onSuccess: () => void query.refetch(),
  });
  const clock = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: 'short',
    timeStyle: 'short',
  });
  const describe = (value: z.infer<typeof status>) =>
    t(`diagnosticStatus.${value}`);
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    run.mutate();
  }
  return (
    <>
      <h1>{t('diagnostics')}</h1>
      <form className="settings" onSubmit={submit}>
        <h2>{t('localDiagnostics')}</h2>
        <p>{t('diagnosticScope')}</p>
        <label className="checkbox-row">
          <input
            type="checkbox"
            checked={external}
            onChange={(event) => allow(event.target.checked)}
          />
          <span>{t('externalDns')}</span>
        </label>
        {external && (
          <label className="measurement-filter">
            {t('diagnosticHost')}
            <input
              value={host}
              required
              maxLength={253}
              onChange={(event) => setHost(event.target.value)}
            />
          </label>
        )}
        <button
          className="action-button"
          type="submit"
          disabled={run.isPending}
        >
          {t('runDiagnostics')}
        </button>
        {run.isPending && <p role="status">{t('working')}</p>}
        {run.isError && (
          <p role="status">
            {t(
              run.error.message === 'DIAGNOSTIC_BUSY'
                ? 'diagnosticBusy'
                : run.error.message === 'INVALID_ARGUMENT'
                  ? 'diagnosticInvalid'
                  : 'unavailable',
            )}
          </p>
        )}
      </form>
      <section className="firewall-rules">
        <h2>{t('diagnosticHistory')}</h2>
        {query.isError && <p>{t('unavailable')}</p>}
        {query.data?.runs.length ? (
          <DataTable
            data={query.data.runs}
            label={t('diagnosticHistory')}
            getRowId={(row) => row.id}
            columns={[
              {
                accessorKey: 'observedUtcMs',
                header: t('update'),
                cell: ({ row }) =>
                  clock.format(Number(row.original.observedUtcMs)),
              },
              {
                accessorKey: 'adapter',
                header: t('adapter'),
                cell: ({ row }) => describe(row.original.adapter),
              },
              {
                accessorKey: 'gateway',
                header: t('gatewayQuality'),
                cell: ({ row }) =>
                  row.original.roundTripMs === undefined
                    ? describe(row.original.gateway)
                    : `${row.original.roundTripMs} ms`,
              },
              {
                accessorKey: 'dns',
                header: 'DNS',
                cell: ({ row }) => describe(row.original.dns),
              },
            ]}
          />
        ) : query.data ? (
          <p>{t('noDiagnosticRuns')}</p>
        ) : null}
      </section>
    </>
  );
}

const reportRanges = {
  day: [1, 15],
  week: [7, 60],
  month: [30, 1440],
} as const;

export function ReportsPage() {
  const { t, i18n } = useTranslation();
  const [category, chooseCategory] = useState<UsageCategory>('adapter');
  const [seriesKey, chooseSeries] = useState('');
  const [format, setFormat] = useState('csv');
  const [range, setRange] = useState<keyof typeof reportRanges>('day');
  const [includeLabel, include] = useState(false);
  const [end] = useState(() => Math.floor(Date.now() / 900000) * 900000);
  const [days, grainMinutes] = reportRanges[range];
  const start = end - days * 86400000;
  const options = useUsageSeries(category);
  const rows = options.data?.series ?? [];
  const key = rows.some((row) => row.key === seriesKey)
    ? seriesKey
    : (rows[0]?.key ?? '');
  const preview = useUsageWindow(category, key, start, end, grainMinutes);
  const save = useMutation({
    mutationFn: () =>
      requestNative('report.export', result, undefined, {
        format,
        includeLabel,
        window: {
          category,
          key,
          fromUtcMs: String(start),
          toUtcMs: String(end),
          grainMinutes,
        },
      }),
  });
  const outcomes: Record<string, string> = {
    saved: 'reportSaved',
    cancelled: 'reportCancelled',
    'file-error': 'reportFileError',
    invalid: 'reportFileError',
  };
  return (
    <>
      <h1>{t('reports')}</h1>
      <section className="settings">
        <h2>{t('usageReport')}</h2>
        <label className="setting-row">
          {t('source')}
          <select
            value={category}
            onChange={(event) => {
              chooseCategory(
                event.target.value === 'application'
                  ? 'application'
                  : 'adapter',
              );
              chooseSeries('');
            }}
          >
            <option value="adapter">{t('adapter')}</option>
            <option value="application">{t('application')}</option>
          </select>
        </label>
        <label className="setting-row">
          {t('usageSeries')}
          <select
            value={key}
            disabled={!rows.length}
            onChange={(event) => chooseSeries(event.target.value)}
          >
            {!rows.length && <option value="">—</option>}
            {rows.map((row) => (
              <option value={row.key} key={row.key}>
                {row.label}
              </option>
            ))}
          </select>
        </label>
        <label className="setting-row">
          {t('usageRange')}
          <select
            value={range}
            onChange={(event) =>
              setRange(event.target.value as keyof typeof reportRanges)
            }
          >
            <option value="day">{t('lastDay')}</option>
            <option value="week">{t('lastWeek')}</option>
            <option value="month">{t('lastMonth')}</option>
          </select>
        </label>
        <label className="setting-row">
          {t('reportFormat')}
          <select
            value={format}
            onChange={(event) => setFormat(event.target.value)}
          >
            <option value="csv">CSV</option>
            <option value="json">JSON</option>
          </select>
        </label>
        <label className="checkbox-row">
          <input
            type="checkbox"
            checked={includeLabel}
            onChange={(event) => include(event.target.checked)}
          />
          <span>{t('includeReportLabel')}</span>
        </label>
        {options.isError || preview.isError ? (
          <p role="status">{t('unavailable')}</p>
        ) : preview.data?.recordedMinutes ? (
          <p className="mono">
            {t('download')} {formatBytes(preview.data.download, i18n.language)}{' '}
            · {t('upload')} {formatBytes(preview.data.upload, i18n.language)}
          </p>
        ) : preview.data || (!options.isPending && !key) ? (
          <p>{t('noUsage')}</p>
        ) : null}
        <button
          className="action-button"
          type="button"
          disabled={!preview.data?.recordedMinutes || save.isPending}
          onClick={() => save.mutate()}
        >
          {t('saveReport')}
        </button>
        {save.data && (
          <p role="status">{t(outcomes[save.data.outcome] ?? 'unavailable')}</p>
        )}
        {save.isError && <p role="status">{t('unavailable')}</p>}
      </section>
    </>
  );
}

function useNotifications(enabled: boolean) {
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

export function NotificationsPage() {
  const { t, i18n } = useTranslation();
  const enabled = usePreferences((state) => state.nativeAlerts);
  const patch = usePreferences((state) => state.patch);
  const query = useNotifications(true);
  const mark = useMutation({
    mutationFn: (id: string) =>
      requestNative('notifications.read', result, undefined, { id }),
    onSuccess: () => void query.refetch(),
  });
  const clock = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: 'short',
    timeStyle: 'short',
  });
  return (
    <>
      <h1>{t('notifications')}</h1>
      <label className="checkbox-row">
        <input
          type="checkbox"
          checked={enabled}
          onChange={(event) => patch({ nativeAlerts: event.target.checked })}
        />
        <span>{t('nativeAlerts')}</span>
      </label>
      {query.isError || mark.isError ? <p>{t('unavailable')}</p> : null}
      {query.isPending && <p role="status">{t('working')}</p>}
      {query.data?.events.length ? (
        <DataTable
          data={query.data.events}
          label={t('notifications')}
          getRowId={(row) => row.id}
          columns={[
            {
              accessorKey: 'observedUtcMs',
              header: t('update'),
              cell: ({ row }) =>
                clock.format(Number(row.original.observedUtcMs)),
            },
            {
              accessorKey: 'kind',
              header: t('event'),
              cell: ({ row }) =>
                row.original.kind === 'quota'
                  ? t('quotaThreshold', { percent: row.original.code })
                  : row.original.kind === 'outage'
                    ? t('gatewayNotice')
                    : t(
                        row.original.kind === 'anomaly'
                          ? 'anomalyNotice'
                          : 'firewallNotice',
                      ),
            },
            {
              id: 'read',
              header: t('connectionState'),
              cell: ({ row }) =>
                row.original.read ? (
                  t('noticeRead')
                ) : (
                  <button
                    className="action-button"
                    type="button"
                    disabled={mark.isPending}
                    onClick={() => mark.mutate(row.original.id)}
                  >
                    {t('markRead')}
                  </button>
                ),
            },
          ]}
        />
      ) : query.data ? (
        <p>{t('noNotifications')}</p>
      ) : null}
    </>
  );
}
