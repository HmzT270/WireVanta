import { PageHeader } from '../../shared/ui/PageHeader';
import { StatusNotice } from '../../shared/ui/StatusNotice';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';
import { usePreferences } from '../../core/preferences';
import { DataTable } from '../../shared/ui/DataTable';
import {
  includesOpenBucket,
  usageInterval,
  useUsageSeries,
  usageSeriesLabel,
  useUsageWindow,
  type UsageCategory,
  type UsageRange,
} from '../history/history';
import { formatBytes } from '../traffic/telemetry';
import { useNotifications } from './NotificationPump';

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
  const describe = (value: z.infer<typeof status>) => (
    <span
      className="status-label"
      data-tone={
        value === 'ready'
          ? 'positive'
          : value === 'skipped'
            ? 'neutral'
            : 'danger'
      }
    >
      {t(`diagnosticStatus.${value}`)}
    </span>
  );
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!run.isPending) run.mutate();
  }
  return (
    <>
      <PageHeader title={t('diagnostics')} />
      <div className="diagnostics-layout">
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
            aria-disabled={run.isPending || undefined}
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
        <section className="results-panel">
          <h2>{t('diagnosticHistory')}</h2>
          {query.isError && (
            <StatusNotice kind="error" title={t('unavailable')} />
          )}
          {query.isPending && (
            <StatusNotice kind="loading" title={t('working')} />
          )}
          {query.data?.runs.length ? (
            <DataTable
              data={query.data.runs}
              label={t('diagnosticHistory')}
              getRowId={(row) => row.id}
              columns={[
                {
                  accessorKey: 'observedUtcMs',
                  header: t('eventTime'),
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
            <StatusNotice kind="empty" title={t('noDiagnosticRuns')} />
          ) : null}
        </section>
      </div>
    </>
  );
}

export function ReportsPage() {
  const { t, i18n } = useTranslation();
  const [category, chooseCategory] = useState<UsageCategory>('adapter');
  const [seriesKey, chooseSeries] = useState('');
  const [format, setFormat] = useState('csv');
  const [range, setRange] = useState<Exclude<UsageRange, 'year'>>('day');
  const [includeLabel, include] = useState(false);
  const [sampledAt] = useState(Date.now);
  const {
    from: start,
    to: end,
    grainMinutes,
  } = usageInterval(sampledAt, range);
  const options = useUsageSeries(category);
  const rows = options.data?.series ?? [];
  const key = rows.some((row) => row.key === seriesKey)
    ? seriesKey
    : (rows[0]?.key ?? '');
  const preview = useUsageWindow(category, key, start, end, grainMinutes);
  const payload = {
    format,
    includeLabel,
    window: {
      category,
      key,
      fromUtcMs: String(start),
      toUtcMs: String(end),
      grainMinutes,
    },
  };
  const save = useMutation({
    mutationFn: (request: typeof payload) =>
      requestNative('report.export', result, undefined, request),
  });
  const matchesSelection =
    JSON.stringify(save.variables) === JSON.stringify(payload);
  const outcomes: Record<string, string> = {
    saved: 'reportSaved',
    cancelled: 'reportCancelled',
    'file-error': 'reportFileError',
    invalid: 'reportFileError',
  };
  return (
    <>
      <PageHeader title={t('reports')} />
      <div className="reports-layout">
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
                  {usageSeriesLabel(row, category, t)}
                </option>
              ))}
            </select>
          </label>
          <label className="setting-row">
            {t('usageRange')}
            <select
              value={range}
              onChange={(event) =>
                setRange(event.target.value as Exclude<UsageRange, 'year'>)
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
        </section>
        <section className="settings">
          <h2>{t('usageTotals')}</h2>
          {includesOpenBucket(preview.data, sampledAt, grainMinutes) && (
            <p>{t('usageOpenBucket')}</p>
          )}
          {options.isError || preview.isError ? (
            <p role="status">{t('unavailable')}</p>
          ) : preview.data?.recordedMinutes ? (
            <dl className="details">
              <div>
                <dt>{t('download')}</dt>
                <dd className="mono">
                  {formatBytes(preview.data.download, i18n.language)}
                </dd>
              </div>
              <div>
                <dt>{t('upload')}</dt>
                <dd className="mono">
                  {formatBytes(preview.data.upload, i18n.language)}
                </dd>
              </div>
              <div>
                <dt>{t('recordedMinutes')}</dt>
                <dd>
                  {new Intl.NumberFormat(i18n.language).format(
                    preview.data.recordedMinutes,
                  )}
                </dd>
              </div>
            </dl>
          ) : preview.data || (!options.isPending && !key) ? (
            <StatusNotice kind="empty" title={t('noUsage')} />
          ) : null}
          <button
            className="action-button"
            data-intent="primary"
            type="button"
            disabled={!preview.data?.recordedMinutes}
            aria-disabled={save.isPending || undefined}
            onClick={() => !save.isPending && save.mutate(payload)}
          >
            {t('saveReport')}
          </button>
          {matchesSelection && save.data && (
            <p
              role="status"
              className="status-label"
              data-tone={
                save.data.outcome === 'saved'
                  ? 'positive'
                  : save.data.outcome === 'cancelled'
                    ? 'neutral'
                    : 'danger'
              }
            >
              {t(outcomes[save.data.outcome] ?? 'unavailable')}
            </p>
          )}
          {matchesSelection && save.isError && (
            <p className="status-label" data-tone="danger" role="status">
              {t('unavailable')}
            </p>
          )}
        </section>
      </div>
    </>
  );
}

export function NotificationsPage() {
  const { t, i18n } = useTranslation();
  const [unreadOnly, showUnread] = useState(false);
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
  const notices = query.data?.events ?? [];
  const unread = notices.filter((notice) => !notice.read);
  const visible = unreadOnly ? unread : notices;
  return (
    <>
      <PageHeader
        title={t('notifications')}
        actions={
          <button
            className="action-button"
            type="button"
            onClick={() => void query.refetch({ cancelRefetch: false })}
          >
            {t('refresh')}
          </button>
        }
      />
      <div className="measurement-filters notice-filters">
        <label className="checkbox-row">
          <input
            type="checkbox"
            checked={enabled}
            onChange={(event) => patch({ nativeAlerts: event.target.checked })}
          />
          <span>{t('nativeAlerts')}</span>
        </label>
        <label className="checkbox-row">
          <input
            type="checkbox"
            checked={unreadOnly}
            onChange={(event) => showUnread(event.target.checked)}
          />
          <span>{t('unreadOnly')}</span>
        </label>
      </div>
      {query.isError || mark.isError ? (
        <StatusNotice kind="error" title={t('unavailable')} />
      ) : null}
      {query.isPending && <StatusNotice kind="loading" title={t('working')} />}
      {visible.length ? (
        <>
          <p className="snapshot-scope">
            {t('unreadInSample', {
              unread: unread.length,
              total: notices.length,
            })}
          </p>
          <DataTable
            data={visible}
            label={t('notifications')}
            getRowId={(row) => row.id}
            columns={[
              {
                accessorKey: 'observedUtcMs',
                header: t('eventTime'),
                cell: ({ row }) =>
                  clock.format(Number(row.original.observedUtcMs)),
              },
              {
                accessorKey: 'kind',
                header: t('event'),
                cell: ({ row }) => {
                  const label =
                    row.original.kind === 'quota'
                      ? t('quotaThreshold', { percent: row.original.code })
                      : row.original.kind === 'outage'
                        ? t('gatewayNotice')
                        : t(
                            row.original.kind === 'anomaly'
                              ? 'anomalyNotice'
                              : 'firewallNotice',
                          );
                  return row.original.read ? (
                    label
                  ) : (
                    <span className="notice-unread">{label}</span>
                  );
                },
              },
              {
                id: 'read',
                header: t('notificationState'),
                cell: ({ row }) => (
                  <span
                    className="status-label"
                    data-tone={row.original.read ? 'neutral' : 'info'}
                  >
                    {t(row.original.read ? 'noticeRead' : 'noticeUnread')}
                  </span>
                ),
              },
              {
                id: 'mark-read',
                header: t('ruleAction'),
                cell: ({ row }) =>
                  row.original.read ? (
                    '—'
                  ) : (
                    <button
                      className="action-button"
                      type="button"
                      aria-disabled={mark.isPending || undefined}
                      onClick={() =>
                        !mark.isPending && mark.mutate(row.original.id)
                      }
                    >
                      {t('markRead')}
                    </button>
                  ),
              },
            ]}
          />
        </>
      ) : query.data ? (
        <StatusNotice
          kind={notices.length && unreadOnly ? 'filtered' : 'empty'}
          title={t(
            notices.length && unreadOnly
              ? 'noUnreadNotices'
              : 'noNotifications',
          )}
        />
      ) : null}
    </>
  );
}
