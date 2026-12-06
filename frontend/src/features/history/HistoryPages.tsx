import { PageHeader } from '../../shared/ui/PageHeader';
import { DataTable } from '../../shared/ui/DataTable';
import { lazy, Suspense, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatBytes } from '../traffic/telemetry';
import { AnomalyPanel } from '../analytics/AnomalyPanel';
import {
  usageChart,
  usageInterval,
  includesOpenBucket,
  useUsageSeries,
  usageSeriesLabel,
  useUsageWindow,
  type UsageCategory,
  type UsageRange,
} from './history';

const AmountChart = lazy(() => import('../traffic/RateChart'));

export function HistoryPage({ analytics = false }: { analytics?: boolean }) {
  const { t, i18n } = useTranslation();
  const [category, setCategory] = useState<UsageCategory>('adapter');
  const [selected, select] = useState('');
  const [range, setRange] = useState<UsageRange>('day');
  const [sampledAt, refresh] = useState(Date.now);
  // The service queries aligned intervals, including committed minutes from the open bucket.
  const { from, to, closedFrom, closedTo, size, grainMinutes } = usageInterval(
    sampledAt,
    range,
  );
  const series = useUsageSeries(category);
  const available = series.data?.series ?? [];
  const key = available.some((item) => item.key === selected)
    ? selected
    : (available[0]?.key ?? '');
  const query = useUsageWindow(category, key, from, to, grainMinutes);
  const currentComparison = useUsageWindow(
    category,
    analytics && closedTo !== to ? key : '',
    closedFrom,
    closedTo,
    grainMinutes,
  );
  const previous = useUsageWindow(
    category,
    analytics ? key : '',
    closedFrom - size,
    closedFrom,
    grainMinutes,
  );
  const data = query.data;
  const grainMs = grainMinutes * 60_000;
  const hasOpenBucket = includesOpenBucket(data, sampledAt, grainMinutes);
  const locale = i18n.language;
  const utcFormat = new Intl.DateTimeFormat(locale, {
    dateStyle: 'short',
    timeStyle: 'short',
    timeZone: 'UTC',
  });
  const sum = (item: typeof data) =>
    item?.recordedMinutes
      ? String(BigInt(item.download) + BigInt(item.upload))
      : undefined;
  const latest = sum(data);
  const comparison = closedTo === to ? data : currentComparison.data;
  const comparableLatest = sum(comparison);
  const earlier = sum(previous.data);
  const peak = data?.points.reduce(
    (maximum, point) =>
      Math.max(maximum, Number(point.download) + Number(point.upload)),
    0,
  );
  const share =
    latest && latest !== '0' && data
      ? Number(data.download) / Number(latest)
      : undefined;
  const trend =
    comparison?.recordedMinutes === previous.data?.recordedMinutes &&
    comparableLatest !== undefined &&
    earlier !== undefined &&
    earlier !== '0'
      ? (Number(comparableLatest) - Number(earlier)) / Number(earlier)
      : undefined;
  return (
    <>
      <PageHeader title={t(analytics ? 'analytics' : 'history')} />
      <div className="measurement-filters">
        <label className="measurement-filter">
          {t('source')}
          <select
            value={category}
            onChange={(event) => {
              setCategory(
                event.target.value === 'application'
                  ? 'application'
                  : 'adapter',
              );
              select('');
            }}
          >
            <option value="adapter">{t('adapter')}</option>
            <option value="application">{t('application')}</option>
          </select>
        </label>
        <label className="measurement-filter">
          {t('usageSeries')}
          <select
            value={key}
            onChange={(event) => select(event.target.value)}
            disabled={!available.length}
          >
            {available.length === 0 && <option value="">—</option>}
            {available.map((item) => (
              <option key={item.key} value={item.key}>
                {usageSeriesLabel(item, category, t)}
              </option>
            ))}
          </select>
        </label>
        <label className="measurement-filter">
          {t('usageRange')}
          <select
            value={range}
            onChange={(event) => setRange(event.target.value as UsageRange)}
          >
            <option value="day">{t('lastDay')}</option>
            <option value="week">{t('lastWeek')}</option>
            <option value="month">{t('lastMonth')}</option>
            <option value="year">{t('last180Days')}</option>
          </select>
        </label>
        <button
          className="action-button"
          type="button"
          onClick={() => {
            refresh(Date.now());
            void series.refetch();
            if (key) void query.refetch();
            if (analytics && key) {
              if (closedTo !== to) void currentComparison.refetch();
              void previous.refetch();
            }
          }}
        >
          {t('refresh')}
        </button>
      </div>
      <div className={analytics ? 'analytics-layout' : 'history-layout'}>
        <div className="history-measurements">
          <section className="measurement-panel">
            <h2>{t('usageTotals')}</h2>
            {series.isError || query.isError ? (
              <p>{t('unavailable')}</p>
            ) : series.isPending || (key && query.isPending) ? (
              <p>{t('working')}</p>
            ) : !data?.recordedMinutes ? (
              <p>{t('noUsage')}</p>
            ) : null}
            <div className="metric-grid">
              <div>
                <span>{t('download')}</span>
                <strong className="mono">
                  {formatBytes(
                    data?.recordedMinutes ? data.download : undefined,
                    locale,
                  )}
                </strong>
              </div>
              <div>
                <span>{t('upload')}</span>
                <strong className="mono">
                  {formatBytes(
                    data?.recordedMinutes ? data.upload : undefined,
                    locale,
                  )}
                </strong>
              </div>
              <div>
                <span>{t('recordedMinutes')}</span>
                <strong className="mono">
                  {data?.recordedMinutes
                    ? new Intl.NumberFormat(locale).format(data.recordedMinutes)
                    : '—'}
                </strong>
              </div>
              {analytics && (
                <div>
                  <span>{t('previousChange')}</span>
                  <strong className="mono">
                    {trend === undefined
                      ? t('comparisonUnavailable')
                      : new Intl.NumberFormat(locale, {
                          style: 'percent',
                          maximumFractionDigits: 1,
                          signDisplay: 'exceptZero',
                        }).format(trend)}
                  </strong>
                </div>
              )}
              {analytics && data?.recordedMinutes ? (
                <>
                  <div>
                    <span>{t('usagePeak')}</span>
                    <strong className="mono">
                      {formatBytes(peak, locale)}
                    </strong>
                  </div>
                  <div>
                    <span>{t('downloadShare')}</span>
                    <strong className="mono">
                      {share === undefined
                        ? '—'
                        : new Intl.NumberFormat(locale, {
                            style: 'percent',
                          }).format(share)}
                    </strong>
                  </div>
                </>
              ) : null}
            </div>
            {data?.recordedMinutes ? (
              <>
                {hasOpenBucket && <p>{t('usageOpenBucket')}</p>}
                <p>{t('historyChartUtc')}</p>
                <div className="rate-legend">
                  <span>{t('download')}</span>
                  <span>{t('upload')}</span>
                </div>
                <Suspense fallback={<p>{t('working')}</p>}>
                  <AmountChart
                    label={t('usageChart')}
                    rate={false}
                    points={usageChart(data, from, to, grainMs)}
                  />
                </Suspense>
              </>
            ) : null}
          </section>
          {!analytics && data?.points.length ? (
            <section className="history-intervals">
              <h2>{t('historyIntervalsUtc')}</h2>
              <DataTable
                data={[...data.points].reverse()}
                label={t('historyIntervalsUtc')}
                getRowId={(row) => row.startUtcMs}
                columns={[
                  {
                    accessorKey: 'startUtcMs',
                    header: t('intervalStartUtc'),
                    cell: ({ row }) =>
                      utcFormat.format(Number(row.original.startUtcMs)),
                  },
                  {
                    accessorKey: 'download',
                    header: t('download'),
                    meta: { numeric: true },
                    cell: ({ row }) => (
                      <span className="mono">
                        {formatBytes(
                          row.original.recordedMinutes
                            ? row.original.download
                            : undefined,
                          locale,
                        )}
                      </span>
                    ),
                  },
                  {
                    accessorKey: 'upload',
                    header: t('upload'),
                    meta: { numeric: true },
                    cell: ({ row }) => (
                      <span className="mono">
                        {formatBytes(
                          row.original.recordedMinutes
                            ? row.original.upload
                            : undefined,
                          locale,
                        )}
                      </span>
                    ),
                  },
                  {
                    accessorKey: 'recordedMinutes',
                    header: t('recordedMinutes'),
                    meta: { numeric: true },
                  },
                ]}
              />
            </section>
          ) : null}
        </div>
        {analytics && <AnomalyPanel />}
      </div>
    </>
  );
}
