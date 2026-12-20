import { PageHeader } from '../../shared/ui/PageHeader';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { DataTable } from '../../shared/ui/DataTable';
import { StatusNotice } from '../../shared/ui/StatusNotice';
import {
  endpoint,
  formatBytes,
  useTelemetry,
  type Application,
  type Connection,
} from './telemetry';

import { RatePanel, SampleState } from './RatePanel';
import {
  useApplicationPage,
  useConnectionPage,
  type ApplicationObservation,
  type ConnectionObservation,
  type PageInfo,
} from './observationQueries';

type ApplicationRow = Application &
  Partial<Omit<ApplicationObservation, 'application'>>;
type ConnectionRow = Connection &
  Partial<Omit<ConnectionObservation, 'connection'>>;

function isUnknownApplication(row: ApplicationRow) {
  return (
    row.processId === 0 &&
    (!row.processCount ||
      row.processes?.every((process) => process.processId === 0))
  );
}

function ObservationControls({
  info,
  error,
  go,
  refresh,
}: {
  info?: PageInfo;
  error?: string;
  go: (cursor: string) => void;
  refresh: () => void;
}) {
  const { t, i18n } = useTranslation();
  const observed = Number(info?.observedUtcMs);
  const time =
    observed > 0
      ? new Intl.DateTimeFormat(i18n.language, { timeStyle: 'medium' }).format(
          observed,
        )
      : undefined;
  return (
    <div className="page-actions observation-controls">
      {info && (
        <p className="snapshot-scope">
          {t('observationScope', {
            matched: info.matchedCount,
            observed: info.observedCount,
          })}
          {info.truncated && ` ${t('observationLimited')}`}
          {time && ` · ${time}`}
        </p>
      )}
      {error && (
        <StatusNotice
          kind={error === 'OBSERVATION_EXPIRED' ? 'warning' : 'error'}
          title={t(
            error === 'OBSERVATION_EXPIRED'
              ? 'observationExpired'
              : error === 'PERMISSION_REQUIRED'
                ? 'permissionRequired'
                : 'unavailable',
          )}
        />
      )}
      {info?.previousCursor && (
        <button
          type="button"
          className="action-button"
          onClick={() => go(info.previousCursor)}
        >
          {t('previousPage')}
        </button>
      )}
      {info?.nextCursor && (
        <button
          type="button"
          className="action-button"
          onClick={() => go(info.nextCursor)}
        >
          {t('nextPage')}
        </button>
      )}
      <button type="button" className="action-button" onClick={refresh}>
        {t('refresh')}
      </button>
    </div>
  );
}

export function TrafficPage() {
  const { t } = useTranslation();
  return (
    <>
      <PageHeader
        title={t('traffic')}
        actions={
          <Link className="action-button" to="/history">
            {t('history')}
          </Link>
        }
      />
      <RatePanel />
    </>
  );
}

export function ApplicationsPage() {
  const { t, i18n } = useTranslation();
  const [filter, setFilter] = useState('');
  const [selection, select] = useState('');
  const [sort, setSort] = useState('traffic');
  const query = useTelemetry();
  const server = useApplicationPage(filter, sort);
  const info = server.query.data?.info;
  const source = server.enabled
    ? info?.sourceState
    : query.data?.attributionStatus;
  const applications: ApplicationRow[] = server.enabled
    ? (server.query.data?.items.map(({ application, ...identity }) => ({
        ...application,
        ...identity,
      })) ?? [])
    : (query.data?.applications ?? []);
  const rowKey = (row: Application & { id?: string }) =>
    row.id ?? JSON.stringify([row.processId, row.name]);
  const rows = server.enabled
    ? applications
    : applications.filter((row) =>
        (row.processId === 0 ? t('unknownProcess') : row.name)
          .toLocaleLowerCase(i18n.language)
          .includes(filter.trim().toLocaleLowerCase(i18n.language)),
      );
  const selected = rows.find((row) => rowKey(row) === selection);
  return (
    <>
      <PageHeader title={t('applications')} />
      {(!server.enabled || !server.query.isError) && (
        <SampleState
          query={server.enabled ? server.query : query}
          source={source}
        />
      )}
      {server.enabled && (
        <ObservationControls
          info={info}
          error={server.query.error?.message}
          go={server.go}
          refresh={server.refresh}
        />
      )}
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
      {(applications.length > 0 ||
        (server.enabled &&
          source !== 'disabled' &&
          source !== 'unavailable')) && (
        <div className="measurement-filters">
          <label className="measurement-filter">
            {t('filterApplications')}
            <input
              type="search"
              maxLength={128}
              value={filter}
              onChange={(event) => setFilter(event.target.value)}
            />
          </label>
          {server.enabled && (
            <label className="measurement-filter">
              {t('observationSort')}
              <select
                value={sort}
                onChange={(event) => setSort(event.target.value)}
              >
                <option value="traffic">{t('traffic')}</option>
                <option value="name">{t('application')}</option>
              </select>
            </label>
          )}
        </div>
      )}
      {rows.length > 0 ? (
        <div className="table-with-details">
          <section className="table-panel" aria-label={t('applications')}>
            {!server.enabled && (
              <p className="snapshot-scope">
                {t('applicationSampleScope', {
                  shown: rows.length,
                  observed: applications.length,
                })}
              </p>
            )}
            <DataTable<ApplicationRow>
              data={rows}
              label={t('applications')}
              getRowId={rowKey}
              columns={[
                {
                  accessorKey: 'name',
                  header: t('application'),
                  cell: ({ row }) => (
                    <button
                      className="table-link"
                      type="button"
                      aria-pressed={rowKey(row.original) === selection}
                      onClick={() => select(rowKey(row.original))}
                    >
                      {row.original.iconData && (
                        <img
                          className="application-icon"
                          src={row.original.iconData}
                          alt=""
                        />
                      )}
                      {isUnknownApplication(row.original)
                        ? t('unknownProcess')
                        : row.original.name}
                    </button>
                  ),
                },
                {
                  accessorKey: 'processId',
                  header: server.enabled ? t('applicationProcesses') : 'PID',
                  meta: { numeric: true },
                  cell: ({ row }) => (
                    <span className="mono">
                      {server.enabled
                        ? (row.original.processCount ?? '—')
                        : row.original.processId || '—'}
                    </span>
                  ),
                },
                {
                  accessorKey: 'downloadBytes',
                  header: t('download'),
                  meta: { numeric: true },
                  cell: ({ row }) => (
                    <span className="mono">
                      {formatBytes(row.original.downloadBytes, i18n.language)}
                    </span>
                  ),
                },
                {
                  accessorKey: 'uploadBytes',
                  header: t('upload'),
                  meta: { numeric: true },
                  cell: ({ row }) => (
                    <span className="mono">
                      {formatBytes(row.original.uploadBytes, i18n.language)}
                    </span>
                  ),
                },
              ]}
            />
          </section>
          {selected && (
            <section className="selection-details">
              <h2>
                {isUnknownApplication(selected)
                  ? t('unknownProcess')
                  : selected.name}
              </h2>
              <dl className="details">
                <div>
                  <dt>PID</dt>
                  <dd className="mono">{selected.processId || '—'}</dd>
                </div>
                <div>
                  <dt>{t('download')}</dt>
                  <dd className="mono">
                    {formatBytes(selected.downloadBytes, i18n.language)}
                  </dd>
                </div>
                <div>
                  <dt>{t('upload')}</dt>
                  <dd className="mono">
                    {formatBytes(selected.uploadBytes, i18n.language)}
                  </dd>
                </div>
              </dl>
              {selected.processes && !isUnknownApplication(selected) && (
                <div className="application-processes">
                  <h3>{t('applicationProcesses')}</h3>
                  {!selected.metadataVerified && (
                    <p>{t('unverifiedApplication')}</p>
                  )}
                  <ul>
                    {selected.processes.map((process) => (
                      <li
                        key={`${process.processId}:${process.createdFileTime}`}
                        className="mono"
                      >
                        PID {process.processId} ·{' '}
                        {formatBytes(process.downloadBytes, i18n.language)} /{' '}
                        {formatBytes(process.uploadBytes, i18n.language)}
                      </li>
                    ))}
                  </ul>
                  {(selected.processCount ?? 0) > selected.processes.length && (
                    <p>
                      {t('applicationProcessLimit', {
                        shown: selected.processes.length,
                        total: selected.processCount,
                      })}
                    </p>
                  )}
                </div>
              )}
            </section>
          )}
        </div>
      ) : (
        source === 'ready' && (
          <StatusNotice
            kind={filter.trim() ? 'filtered' : 'empty'}
            title={t(filter.trim() ? 'noApplicationMatches' : 'noApplications')}
          />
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
  const [selection, select] = useState('');
  const [sort, setSort] = useState('protocol');
  const [listenersOnly, setListenersOnly] = useState(false);
  const query = useTelemetry();
  const server = useConnectionPage(
    filter,
    protocol === 'all' ? '' : protocol,
    family === 'all' ? '' : family,
    sort,
    listenersOnly,
  );
  const info = server.query.data?.info;
  const search = filter.trim().toLowerCase();
  const connections: ConnectionRow[] = server.enabled
    ? (server.query.data?.items.map(({ connection, ...owner }) => ({
        ...connection,
        ...owner,
      })) ?? [])
    : (query.data?.connections ?? []);
  const rowKey = (row: ConnectionRow) =>
    row.id ??
    JSON.stringify([
      row.protocol,
      row.processId,
      row.localAddress,
      row.localPort,
      row.remoteAddress,
      row.remotePort,
    ]);
  const rows = server.enabled
    ? connections
    : connections.filter(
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
  // UDP sockets of one process can share an endpoint, so repeated keys get an occurrence number.
  const occurrences = new Map<string, number>();
  const rowIds = new Map<ConnectionRow, string>();
  for (const row of rows) {
    const key = rowKey(row);
    const occurrence = occurrences.get(key) ?? 0;
    occurrences.set(key, occurrence + 1);
    rowIds.set(row, occurrence === 0 ? key : `${key}#${occurrence}`);
  }
  const selected = rows.find((row) => rowKey(row) === selection);
  return (
    <>
      <PageHeader title={t('connections')} />
      {(!server.enabled || !server.query.isError) && (
        <SampleState
          query={server.enabled ? server.query : query}
          source={
            server.enabled ? info?.sourceState : query.data?.connectionStatus
          }
        />
      )}
      {server.enabled && (
        <ObservationControls
          info={info}
          error={server.query.error?.message}
          go={server.go}
          refresh={server.refresh}
        />
      )}
      <div className="measurement-filters">
        <label className="measurement-filter">
          {t('filterConnections')}
          <input
            type="search"
            maxLength={128}
            value={filter}
            onChange={(event) => setFilter(event.target.value)}
          />
        </label>
        {server.enabled && (
          <>
            <label className="measurement-filter">
              {t('observationSort')}
              <select
                value={sort}
                onChange={(event) => setSort(event.target.value)}
              >
                <option value="protocol">{t('protocol')}</option>
                <option value="pid">PID</option>
              </select>
            </label>
            <label className="checkbox-row">
              <input
                type="checkbox"
                checked={listenersOnly}
                onChange={(event) => setListenersOnly(event.target.checked)}
              />
              {t('listeningEndpointsOnly')}
            </label>
          </>
        )}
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
        <div className="table-with-details">
          <section className="table-panel" aria-label={t('connections')}>
            {!server.enabled && (
              <p className="snapshot-scope">
                {t('connectionSampleScope', {
                  shown: rows.length,
                  observed: connections.length,
                })}
              </p>
            )}
            <DataTable<ConnectionRow>
              data={rows}
              label={t('connections')}
              getRowId={(row) => rowIds.get(row) ?? rowKey(row)}
              columns={[
                { accessorKey: 'protocol', header: t('protocol') },
                {
                  id: 'local',
                  header: t('localEndpoint'),
                  cell: ({ row }) => (
                    <button
                      className="table-link mono connection-endpoint"
                      type="button"
                      aria-pressed={rowKey(row.original) === selection}
                      onClick={() => select(rowKey(row.original))}
                    >
                      {endpoint(
                        row.original.localAddress,
                        row.original.localPort,
                      )}
                    </button>
                  ),
                },
                {
                  id: 'remote',
                  header: t('remoteEndpoint'),
                  cell: ({ row }) => {
                    const value = endpoint(
                      row.original.remoteAddress,
                      row.original.remotePort,
                    );
                    return row.original.state === 'Listen' ||
                      (row.original.protocol === 'UDP' &&
                        !row.original.remoteAddress) ? (
                      <span
                        className="connection-listener"
                        title={value === '—' ? undefined : value}
                      >
                        {t(
                          row.original.protocol === 'UDP'
                            ? 'udpLocalEndpoint'
                            : 'noRemoteListener',
                        )}
                      </span>
                    ) : (
                      <span className="mono connection-endpoint">{value}</span>
                    );
                  },
                },
                {
                  accessorKey: 'processId',
                  header: t('connectionOwner'),
                  cell: ({ row }) => (
                    <span className="application-name">
                      {row.original.iconData && (
                        <img
                          className="application-icon"
                          src={row.original.iconData}
                          alt=""
                        />
                      )}
                      <span>
                        {row.original.ownerName ??
                          t('connectionOwnerUnverified')}{' '}
                        <span className="mono">
                          {row.original.processId || '—'}
                        </span>
                      </span>
                    </span>
                  ),
                },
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
          </section>
          {selected && (
            <section className="selection-details">
              <h2>{t('connectionDetails')}</h2>
              <dl className="details">
                <div>
                  <dt>{t('protocol')}</dt>
                  <dd>{selected.protocol}</dd>
                </div>
                <div>
                  <dt>{t('localEndpoint')}</dt>
                  <dd className="mono">
                    {endpoint(selected.localAddress, selected.localPort)}
                  </dd>
                </div>
                <div>
                  <dt>{t('remoteEndpoint')}</dt>
                  <dd className="mono">
                    {endpoint(selected.remoteAddress, selected.remotePort)}
                  </dd>
                </div>
                <div>
                  <dt>PID</dt>
                  <dd className="mono">{selected.processId || '—'}</dd>
                </div>
                <div>
                  <dt>{t('connectionOwner')}</dt>
                  <dd>
                    {selected.ownerName ?? t('connectionOwnerUnverified')}
                  </dd>
                </div>
              </dl>
            </section>
          )}
        </div>
      ) : (
        (server.enabled ? info?.sourceState : query.data?.connectionStatus) ===
          'ready' && (
          <StatusNotice
            kind={connections.length ? 'filtered' : 'empty'}
            title={t('noConnections')}
          />
        )
      )}
    </>
  );
}
