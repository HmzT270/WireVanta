import { useState, lazy, Suspense } from 'react';
import { useTranslation } from 'react-i18next';
import { DataTable } from '../../shared/ui/DataTable';
import {
  endpoint,
  formatBytes,
  useAdapterRates,
  useTelemetry,
  type Application,
  type Connection,
} from './telemetry';

const RateChart = lazy(() => import('./RateChart'));

function SampleState({
  query,
  source,
}: {
  query: ReturnType<typeof useTelemetry>;
  source?: 'starting' | 'ready' | 'disabled' | 'degraded' | 'unavailable';
}) {
  const { t } = useTranslation();
  const error = query.error?.message;
  const state =
    error === 'PERMISSION_REQUIRED'
      ? 'permissionRequired'
      : error === 'VERSION_MISMATCH'
        ? 'versionMismatch'
        : query.isError
          ? 'staleMeasurement'
          : source === 'disabled'
            ? 'captureDisabled'
            : source === 'degraded'
              ? 'measurementDegraded'
              : source === 'unavailable'
                ? 'measurementUnavailable'
                : query.isPending || source === 'starting'
                  ? 'working'
                  : null;
  return state ? (
    <p className="measurement-state" role="status">
      {t(state)}
    </p>
  ) : null;
}

export function RatePanel({ overview = false }: { overview?: boolean }) {
  const { t, i18n } = useTranslation();
  const { query, adapters, current, select, points } = useAdapterRates();
  const locale = i18n.language;
  return (
    <section className="measurement-panel" aria-label={t('liveTraffic')}>
      <div className="measurement-heading">
        <h2>{t('liveTraffic')}</h2>
        {adapters.length > 0 && (
          <select
            aria-label={t('adapter')}
            value={current?.id}
            onChange={(event) => select(event.target.value)}
          >
            {adapters.map((row) => (
              <option key={row.id} value={row.id}>
                {row.name}
              </option>
            ))}
          </select>
        )}
      </div>
      <SampleState query={query} source={query.data?.adapterStatus} />
      <div className="metric-grid">
        <div>
          <span>{t('download')}</span>
          <strong className="mono">
            {formatBytes(current?.downloadPerSecond, locale, true)}
          </strong>
        </div>
        <div>
          <span>{t('upload')}</span>
          <strong className="mono">
            {formatBytes(current?.uploadPerSecond, locale, true)}
          </strong>
        </div>
        {!overview && (
          <div>
            <span>{t('downloadTotal')}</span>
            <strong className="mono">
              {formatBytes(current?.downloadBytes, locale)}
            </strong>
          </div>
        )}
        {!overview && (
          <div>
            <span>{t('uploadTotal')}</span>
            <strong className="mono">
              {formatBytes(current?.uploadBytes, locale)}
            </strong>
          </div>
        )}
      </div>
      {points.length > 1 && (
        <>
          <div className="rate-legend">
            <span>{t('download')}</span>
            <span>{t('upload')}</span>
          </div>
          <Suspense fallback={<p>{t('working')}</p>}>
            <RateChart points={points} />
          </Suspense>
        </>
      )}
    </section>
  );
}

export function TrafficPage() {
  const { t } = useTranslation();
  return (
    <>
      <h1>{t('traffic')}</h1>
      <RatePanel />
    </>
  );
}

export function ApplicationsPage() {
  const { t, i18n } = useTranslation();
  const [filter, setFilter] = useState('');
  const query = useTelemetry();
  const rows = (query.data?.applications ?? []).filter((row) =>
    (row.processId === 0 ? t('unknownProcess') : row.name)
      .toLocaleLowerCase(i18n.language)
      .includes(filter.trim().toLocaleLowerCase(i18n.language)),
  );
  return (
    <>
      <h1>{t('applications')}</h1>
      <SampleState query={query} source={query.data?.attributionStatus} />
      {query.data?.persistenceLostBuckets &&
        query.data.persistenceLostBuckets !== '0' && (
          <p role="status">
            {t('usagePersistenceLost', {
              count: Number(query.data.persistenceLostBuckets),
            })}
          </p>
        )}
      {query.data?.attributionStatus === 'degraded' && (
        <p>
          {t('droppedEvents', {
            etw: query.data.etwLostEvents,
            queue: query.data.queueLostEvents,
          })}
        </p>
      )}
      <label className="measurement-filter">
        {t('filterApplications')}
        <input
          value={filter}
          onChange={(event) => setFilter(event.target.value)}
        />
      </label>
      {rows.length > 0 ? (
        <DataTable<Application>
          data={rows}
          label={t('applications')}
          columns={[
            {
              accessorKey: 'name',
              header: t('application'),
              cell: ({ row }) =>
                row.original.processId === 0
                  ? t('unknownProcess')
                  : row.original.name,
            },
            {
              accessorKey: 'processId',
              header: 'PID',
              cell: ({ row }) => (
                <span className="mono">{row.original.processId || '—'}</span>
              ),
            },
            {
              accessorKey: 'downloadBytes',
              header: t('download'),
              cell: ({ row }) =>
                formatBytes(row.original.downloadBytes, i18n.language),
            },
            {
              accessorKey: 'uploadBytes',
              header: t('upload'),
              cell: ({ row }) =>
                formatBytes(row.original.uploadBytes, i18n.language),
            },
          ]}
        />
      ) : (
        query.data?.attributionStatus === 'ready' && (
          <p>{t('noApplications')}</p>
        )
      )}
    </>
  );
}

export function ConnectionsPage() {
  const { t } = useTranslation();
  const [filter, setFilter] = useState('');
  const [protocol, setProtocol] = useState('all');
  const [family, setFamily] = useState('all');
  const query = useTelemetry();
  const search = filter.trim().toLowerCase();
  const rows = (query.data?.connections ?? []).filter(
    (row) =>
      (protocol === 'all' || row.protocol === protocol) &&
      (family === 'all' ||
        (row.localAddress.includes(':') ? '6' : '4') === family) &&
      [
        row.localAddress,
        row.remoteAddress,
        row.processId,
        row.localPort,
        row.remotePort,
        row.state,
      ].some((value) => value?.toString().toLowerCase().includes(search)),
  );
  return (
    <>
      <h1>{t('connections')}</h1>
      <SampleState query={query} source={query.data?.connectionStatus} />
      <div className="measurement-filters">
        <label className="measurement-filter">
          {t('filterConnections')}
          <input
            value={filter}
            onChange={(event) => setFilter(event.target.value)}
          />
        </label>
        <label className="measurement-filter">
          {t('protocol')}
          <select
            value={protocol}
            onChange={(event) => setProtocol(event.target.value)}
          >
            <option value="all">{t('all')}</option>
            <option>TCP</option>
            <option>UDP</option>
          </select>
        </label>
        <label className="measurement-filter">
          {t('addressFamily')}
          <select
            value={family}
            onChange={(event) => setFamily(event.target.value)}
          >
            <option value="all">{t('all')}</option>
            <option value="4">IPv4</option>
            <option value="6">IPv6</option>
          </select>
        </label>
      </div>
      {rows.length > 0 ? (
        <DataTable<Connection>
          data={rows}
          label={t('connections')}
          columns={[
            { accessorKey: 'protocol', header: t('protocol') },
            {
              id: 'local',
              header: t('localEndpoint'),
              cell: ({ row }) => (
                <span className="mono">
                  {endpoint(row.original.localAddress, row.original.localPort)}
                </span>
              ),
            },
            {
              id: 'remote',
              header: t('remoteEndpoint'),
              cell: ({ row }) => (
                <span className="mono">
                  {endpoint(
                    row.original.remoteAddress,
                    row.original.remotePort,
                  )}
                </span>
              ),
            },
            { accessorKey: 'processId', header: 'PID' },
            {
              accessorKey: 'state',
              header: t('connectionState'),
              cell: ({ row }) =>
                row.original.state
                  ? t(`tcpState.${row.original.state}`, {
                      defaultValue: row.original.state,
                    })
                  : '—',
            },
          ]}
        />
      ) : (
        query.data?.connectionStatus === 'ready' && <p>{t('noConnections')}</p>
      )}
    </>
  );
}
