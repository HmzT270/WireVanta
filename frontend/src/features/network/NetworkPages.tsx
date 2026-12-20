import { PageHeader } from '../../shared/ui/PageHeader';
import { useQuery } from '@tanstack/react-query';
import { lazy, Suspense, useMemo, useState } from 'react';
import { Link } from 'react-router';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { create } from 'zustand';
import { requestNative } from '../../core/bridge';
import { DataTable } from '../../shared/ui/DataTable';
import { StatusNotice } from '../../shared/ui/StatusNotice';

const textList = z.array(z.string());
const networkSchema = z.object({
  adapters: z.array(
    z.object({
      id: z.string(),
      name: z.string(),
      kind: z.string(),
      classification: z.string().optional(),
      defaultV4: z.boolean().optional(),
      defaultV6: z.boolean().optional(),
      up: z.boolean(),
      addresses: textList,
      gateways: textList,
      dnsServers: textList,
      canReadNeighbors: z.boolean(),
    }),
  ),
  quality: z.object({
    status: z.enum(['starting', 'ready', 'unavailable', 'disabled']),
    adapterId: z.string(),
    target: z.string(),
    roundTripMs: z.number().optional(),
    jitterMs: z.number().optional(),
    timeoutPercent: z.number().optional(),
    outageSinceUtcMs: z.string().optional(),
    samples: z
      .array(
        z.object({
          observedUtcMs: z.string(),
          roundTripMs: z.number().optional(),
        }),
      )
      .max(20),
  }),
});
const neighbor = z.object({
  id: z.string().regex(/^[0-9A-F]{64}$/),
  address: z.string(),
  hardwareAddress: z.string(),
  state: z.string(),
  firstSeenUtcMs: z.string(),
  lastSeenUtcMs: z.string(),
});
const neighborsSchema = z.object({ neighbors: z.array(neighbor).max(200) });
const QualityChart = lazy(() => import('../traffic/RateChart'));

export function useNetwork() {
  return useQuery({
    queryKey: ['network'],
    queryFn: ({ signal }) =>
      requestNative('network.get', networkSchema, signal),
    refetchInterval: 10000,
    retry: false,
  });
}

function NetworkStatus({ query }: { query: ReturnType<typeof useNetwork> }) {
  const { t } = useTranslation();
  return query.isError ? (
    <StatusNotice kind="error" title={t('unavailable')} />
  ) : query.isPending ? (
    <StatusNotice kind="loading" title={t('working')} />
  ) : null;
}

export function AdaptersPage() {
  const { t } = useTranslation();
  const query = useNetwork();
  const [advanced, showAdvanced] = useState(false);
  const adapters = (query.data?.adapters ?? []).filter(
    (item) =>
      advanced ||
      !item.classification ||
      item.defaultV4 ||
      item.defaultV6 ||
      (item.up &&
        ['ethernet', 'wifi', 'physical'].includes(item.classification)),
  );
  return (
    <>
      <PageHeader
        title={t('adapters')}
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
      <NetworkStatus query={query} />
      <label className="checkbox-row">
        <input
          type="checkbox"
          checked={advanced}
          onChange={(event) => showAdvanced(event.target.checked)}
        />
        {t('adapterAdvanced')}
      </label>
      <div className="network-adapters">
        {adapters.map((item, index) => (
          <details
            key={item.id}
            className="adapter-summary"
            open={index === 0 || undefined}
          >
            <summary>
              <strong>{item.name}</strong>
              <span className="adapter-status">
                <span>{item.kind}</span>
                <span
                  className="status-label"
                  data-tone={item.up ? 'positive' : 'neutral'}
                >
                  {t(item.up ? 'adapterUp' : 'adapterDown')}
                </span>
                {item.defaultV4 && (
                  <span className="status-label">{t('adapterDefaultV4')}</span>
                )}
                {item.defaultV6 && (
                  <span className="status-label">{t('adapterDefaultV6')}</span>
                )}
              </span>
            </summary>
            <dl className="details">
              {(['addresses', 'gateways', 'dnsServers'] as const).map(
                (field) => (
                  <div key={field}>
                    <dt>{t(field)}</dt>
                    <dd className="mono" dir="ltr">
                      {item[field].length === 0
                        ? '—'
                        : item[field].map((address) => (
                            <span key={address}>{address}</span>
                          ))}
                    </dd>
                  </div>
                ),
              )}
            </dl>
          </details>
        ))}
      </div>
      {query.data && adapters.length === 0 && (
        <StatusNotice kind="empty" title={t('measurementUnavailable')} />
      )}
      <nav className="related-pages" aria-label={t('adapters')}>
        <Link to="/traffic">{t('traffic')}</Link>
        <Link to="/devices">{t('devices')}</Link>
        <Link to="/quotas">{t('quotas')}</Link>
      </nav>
    </>
  );
}

const labelsKey = 'wirevanta.deviceLabels';
const labelSchema = z.record(
  z.string().regex(/^[0-9A-F]{64}$/),
  z.string().max(64),
);

function readLabels(): Record<string, string> {
  try {
    return labelSchema.parse(
      JSON.parse(localStorage.getItem(labelsKey) ?? '{}'),
    );
  } catch {
    return {};
  }
}

const useDeviceLabels = create<{
  labels: Record<string, string>;
  save: (id: string, text: string) => boolean;
}>((set, get) => ({
  labels: readLabels(),
  save: (id, text) => {
    const next = { ...get().labels };
    delete next[id];
    if (text) next[id] = text;
    const labels = Object.fromEntries(Object.entries(next).slice(-256));
    try {
      localStorage.setItem(labelsKey, JSON.stringify(labels));
    } catch {
      return false;
    }
    set({ labels });
    return true;
  },
}));

type Neighbor = z.infer<typeof neighbor>;

function DeviceLabel({ device }: { device: Neighbor }) {
  const { t } = useTranslation();
  const label = useDeviceLabels((state) => state.labels[device.id] ?? '');
  const save = useDeviceLabels((state) => state.save);
  const [draft, setDraft] = useState<string | null>(null);
  const [status, setStatus] = useState<'saved' | 'error'>();
  return (
    <form
      className="device-label-editor"
      onSubmit={(event) => {
        event.preventDefault();
        if (draft === null) return;
        if (save(device.id, draft)) {
          setDraft(null);
          setStatus('saved');
        } else {
          setStatus('error');
        }
      }}
    >
      <input
        className="device-label"
        maxLength={64}
        aria-label={`${t('deviceLabel')} ${device.address}`}
        placeholder={t('deviceLabel')}
        value={draft ?? label}
        onChange={(event) => {
          setDraft(event.target.value);
          setStatus(undefined);
        }}
        onKeyDown={(event) => {
          if (event.key === 'Escape') {
            setDraft(null);
            setStatus(undefined);
          }
        }}
      />
      {draft !== null && (
        <span className="page-actions">
          <button className="action-button" type="submit">
            {t('saveDeviceLabel')}
          </button>
          <button
            className="action-button"
            type="button"
            onClick={() => {
              setDraft(null);
              setStatus(undefined);
            }}
          >
            {t('cancelDeviceLabel')}
          </button>
        </span>
      )}
      {status && (
        <span
          className="status-label"
          data-tone={status === 'saved' ? 'positive' : 'danger'}
          role="status"
        >
          {t(status === 'saved' ? 'deviceLabelSaved' : 'deviceLabelSaveError')}
        </span>
      )}
    </form>
  );
}

export function DevicesPage() {
  const { t, i18n } = useTranslation();
  const network = useNetwork();
  const [selected, select] = useState('');
  const adapters =
    network.data?.adapters.filter((row) => row.canReadNeighbors) ?? [];
  const adapter = adapters.some((row) => row.id === selected) ? selected : '';
  const devices = useQuery({
    queryKey: ['neighbors', adapter],
    enabled: false,
    retry: false,
    queryFn: ({ signal }) =>
      requestNative('network.neighbors', neighborsSchema, signal, {
        adapterId: adapter,
      }),
  });
  const columns = useMemo<ColumnDef<Neighbor>[]>(() => {
    const clock = new Intl.DateTimeFormat(i18n.language, {
      dateStyle: 'short',
      timeStyle: 'short',
    });
    return [
      {
        id: 'label',
        header: t('deviceLabel'),
        cell: ({ row }) => <DeviceLabel device={row.original} />,
      },
      { accessorKey: 'address', header: t('addresses') },
      { accessorKey: 'hardwareAddress', header: t('hardwareAddress') },
      {
        accessorKey: 'firstSeenUtcMs',
        header: t('firstSeen'),
        cell: ({ row }) => clock.format(Number(row.original.firstSeenUtcMs)),
      },
      {
        accessorKey: 'lastSeenUtcMs',
        header: t('lastSeen'),
        cell: ({ row }) => clock.format(Number(row.original.lastSeenUtcMs)),
      },
    ];
  }, [i18n.language, t]);
  return (
    <>
      <PageHeader title={t('devices')} />
      <section className="device-source">
        <p>{t('devicesScope')}</p>
        <p>{t('deviceLabelScope')}</p>
        <NetworkStatus query={network} />
        <div className="measurement-filters">
          <label className="measurement-filter">
            {t('adapter')}
            <select
              value={adapter}
              onChange={(event) => select(event.target.value)}
            >
              <option value="">{t('selectAdapter')}</option>
              {adapters.map((row) => (
                <option key={row.id} value={row.id}>
                  {row.name}
                </option>
              ))}
            </select>
          </label>
          <button
            className="action-button"
            type="button"
            disabled={!adapter}
            onClick={() => void devices.refetch({ cancelRefetch: false })}
          >
            {t('refresh')}
          </button>
        </div>
      </section>
      {devices.isError && (
        <StatusNotice
          kind="error"
          title={t(
            devices.error.message === 'PERMISSION_REQUIRED'
              ? 'permissionRequired'
              : 'unavailable',
          )}
        />
      )}
      {adapters.length > 0 && !adapter && (
        <StatusNotice kind="empty" title={t('selectAdapter')}>
          {t('devicesScope')}
        </StatusNotice>
      )}
      {devices.isFetching && (
        <StatusNotice kind="loading" title={t('working')} />
      )}
      {devices.data && devices.data.neighbors.length === 0 && (
        <StatusNotice kind="empty" title={t('noDevices')} />
      )}
      {adapter && devices.data && devices.data.neighbors.length > 0 && (
        <DataTable<Neighbor>
          label={t('devices')}
          data={devices.data.neighbors}
          columns={columns}
          getRowId={(row) => row.id + ':' + row.address}
        />
      )}
    </>
  );
}

export function QualityPage() {
  const { t, i18n } = useTranslation();
  const query = useNetwork();
  const quality = query.data?.quality;
  const number = new Intl.NumberFormat(i18n.language, {
    maximumFractionDigits: 1,
  });
  const format = (value: number | undefined, unit: string) =>
    value === undefined ? '—' : `${number.format(value)} ${unit}`;
  return (
    <>
      <PageHeader title={t('quality')} />
      <p>{t('qualityScope')}</p>
      <NetworkStatus query={query} />
      {quality && (
        <div className="quality-layout">
          <section className="measurement-panel" aria-label={t('quality')}>
            <h2>{t('gatewayQuality')}</h2>
            {quality.status !== 'ready' && (
              <p>
                {t(
                  quality.status === 'starting'
                    ? 'working'
                    : quality.status === 'disabled'
                      ? 'captureDisabled'
                      : 'measurementUnavailable',
                )}
              </p>
            )}
            {quality.target && <p className="mono">{quality.target}</p>}
            {quality.outageSinceUtcMs && (
              <p role="status">
                {t('outageSince', {
                  time: new Intl.DateTimeFormat(i18n.language, {
                    timeStyle: 'short',
                  }).format(Number(quality.outageSinceUtcMs)),
                })}
              </p>
            )}
            <div className="metric-grid">
              <div>
                <span>{t('roundTrip')}</span>
                <strong className="mono">
                  {format(quality.roundTripMs, 'ms')}
                </strong>
              </div>
              <div>
                <span>{t('jitter')}</span>
                <strong className="mono">
                  {format(quality.jitterMs, 'ms')}
                </strong>
              </div>
              <div>
                <span>{t('timeoutRate')}</span>
                <strong className="mono">
                  {quality.timeoutPercent === undefined
                    ? '—'
                    : new Intl.NumberFormat(i18n.language, {
                        style: 'percent',
                        maximumFractionDigits: 1,
                      }).format(quality.timeoutPercent / 100)}
                </strong>
              </div>
            </div>
            {quality.roundTripMs !== undefined && (
              <p className="metric-note">{t('rttPrecision')}</p>
            )}
          </section>
          {quality.samples.length > 0 && (
            <section className="measurement-panel">
              <h2>{t('roundTrip')}</h2>
              <Suspense fallback={<p role="status">{t('working')}</p>}>
                <QualityChart
                  label={t('gatewayQuality')}
                  latency
                  rate={false}
                  points={quality.samples.map((sample) => ({
                    at: Number(sample.observedUtcMs),
                    down: sample.roundTripMs ?? null,
                    up: null,
                  }))}
                />
              </Suspense>
            </section>
          )}
        </div>
      )}
    </>
  );
}
