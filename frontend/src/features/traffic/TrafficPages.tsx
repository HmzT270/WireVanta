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
  const query = useTelemetry();
  const applications = query.data?.applications ?? [];
  const rowKey = (row: Application) =>
    JSON.stringify([row.processId, row.name]);
  const rows = applications.filter((row) =>
    (row.processId === 0 ? t('unknownProcess') : row.name)
      .toLocaleLowerCase(i18n.language)
      .includes(filter.trim().toLocaleLowerCase(i18n.language)),
  );
  const selected = rows.find((row) => rowKey(row) === selection);
  return (
    <>
      <PageHeader title={t('applications')} />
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
      {applications.length > 0 && (
        <label className="measurement-filter">
          {t('filterApplications')}
          <input
            type="search"
            value={filter}
            onChange={(event) => setFilter(event.target.value)}
          />
        </label>
      )}
      {rows.length > 0 ? (
        <div className="table-with-details">
          <section className="table-panel" aria-label={t('applications')}>
            <p className="snapshot-scope">
              {t('applicationSampleScope', {
                shown: rows.length,
                observed: applications.length,
              })}
            </p>
            <DataTable<Application>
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
                      {row.original.processId === 0
                        ? t('unknownProcess')
                        : row.original.name}
                    </button>
                  ),
                },
                {
                  accessorKey: 'processId',
                  header: 'PID',
                  cell: ({ row }) => (
                    <span className="mono">
                      {row.original.processId || '—'}
                    </span>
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
          </section>
          {selected && (
            <section className="selection-details">
              <h2>
                {selected.processId === 0 ? t('unknownProcess') : selected.name}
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
            </section>
          )}
        </div>
      ) : (
        query.data?.attributionStatus === 'ready' && (
          <StatusNotice
            kind={applications.length ? 'filtered' : 'empty'}
            title={t('noApplications')}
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
  const query = useTelemetry();
  const search = filter.trim().toLowerCase();
  const connections = query.data?.connections ?? [];
  const rowKey = (row: Connection) =>
    JSON.stringify([
      row.protocol,
      row.processId,
      row.localAddress,
      row.localPort,
      row.remoteAddress,
      row.remotePort,
    ]);
  const rows = connections.filter(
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
  const selected = rows.find((row) => rowKey(row) === selection);
  return (
    <>
      <PageHeader title={t('connections')} />
      <SampleState query={query} source={query.data?.connectionStatus} />
      <div className="measurement-filters">
        <label className="measurement-filter">
          {t('filterConnections')}
          <input
            type="search"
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
        <div className="table-with-details">
          <section className="table-panel" aria-label={t('connections')}>
            <p className="snapshot-scope">
              {t('connectionSampleScope', {
                shown: rows.length,
                observed: connections.length,
              })}
            </p>
            <DataTable<Connection>
              data={rows}
              label={t('connections')}
              columns={[
                { accessorKey: 'protocol', header: t('protocol') },
                {
                  id: 'local',
                  header: t('localEndpoint'),
                  cell: ({ row }) => (
                    <button
                      className="table-link mono"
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
              </dl>
            </section>
          )}
        </div>
      ) : (
        query.data?.connectionStatus === 'ready' && (
          <StatusNotice
            kind={connections.length ? 'filtered' : 'empty'}
            title={t('noConnections')}
          />
        )
      )}
    </>
  );
}
