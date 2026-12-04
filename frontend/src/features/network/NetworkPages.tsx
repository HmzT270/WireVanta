import { useQuery } from '@tanstack/react-query';
import { useMemo, useState } from 'react';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { create } from 'zustand';
import { requestNative } from '../../core/bridge';
import { DataTable } from '../../shared/ui/DataTable';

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

function useNetwork() {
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
    <p role="status">{t('unavailable')}</p>
  ) : query.isPending ? (
    <p role="status">{t('working')}</p>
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
      <h1>{t('adapters')}</h1>
      <NetworkStatus query={query} />
      <label className="measurement-filter">
        <input
          type="checkbox"
          checked={advanced}
          onChange={(event) => showAdvanced(event.target.checked)}
        />
        {t('adapterAdvanced')}
      </label>
      <div className="network-adapters">
        {adapters.map((item) => (
          <section key={item.id} className="connection">
            <div className="connection-copy">
              <h2>{item.name}</h2>
              <p>
                {item.kind} · {t(item.up ? 'adapterUp' : 'adapterDown')}
                {item.defaultV4 && ` · ${t('adapterDefaultV4')}`}
                {item.defaultV6 && ` · ${t('adapterDefaultV6')}`}
              </p>
            </div>
            <dl className="details">
              <div>
                <dt>{t('addresses')}</dt>
                <dd className="mono">{item.addresses.join(', ') || '—'}</dd>
              </div>
              <div>
                <dt>{t('gateways')}</dt>
                <dd className="mono">{item.gateways.join(', ') || '—'}</dd>
              </div>
              <div>
                <dt>{t('dnsServers')}</dt>
                <dd className="mono">{item.dnsServers.join(', ') || '—'}</dd>
              </div>
            </dl>
          </section>
        ))}
      </div>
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
  save: (id: string, text: string) => void;
}>((set) => ({
  labels: readLabels(),
  save: (id, text) =>
    set(({ labels }) => {
      const next = { ...labels, [id]: text };
      if (!text) delete next[id];
      const limited = Object.fromEntries(Object.entries(next).slice(-256));
      try {
        localStorage.setItem(labelsKey, JSON.stringify(limited));
      } catch {
        /* Keep the session label. */
      }
      return { labels: limited };
    }),
}));

type Neighbor = z.infer<typeof neighbor>;

function DeviceLabel({ device }: { device: Neighbor }) {
  const { t } = useTranslation();
  const label = useDeviceLabels((state) => state.labels[device.id] ?? '');
  const save = useDeviceLabels((state) => state.save);
  return (
    <input
      className="device-label"
      maxLength={64}
      aria-label={`${t('deviceLabel')} ${device.address}`}
      value={label}
      onChange={(event) => save(device.id, event.target.value)}
    />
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
      <h1>{t('devices')}</h1>
      <p>{t('devicesScope')}</p>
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
          disabled={!adapter || devices.isFetching}
          onClick={() => void devices.refetch()}
        >
          {t('refresh')}
        </button>
      </div>
      {devices.isError && (
        <p role="status">
          {t(
            devices.error.message === 'PERMISSION_REQUIRED'
              ? 'permissionRequired'
              : 'unavailable',
          )}
        </p>
      )}
      {devices.data && devices.data.neighbors.length === 0 && (
        <p>{t('noDevices')}</p>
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
      <h1>{t('quality')}</h1>
      <p>{t('qualityScope')}</p>
      <NetworkStatus query={query} />
      {quality && (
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
              <strong className="mono">{format(quality.jitterMs, 'ms')}</strong>
            </div>
            <div>
              <span>{t('timeoutRate')}</span>
              <strong className="mono">
                {format(quality.timeoutPercent, '%')}
              </strong>
            </div>
          </div>
        </section>
      )}
    </>
  );
}
