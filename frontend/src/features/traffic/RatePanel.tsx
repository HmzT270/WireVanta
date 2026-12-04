import { lazy, Suspense, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatBytes, useAdapterRates, useTelemetry } from './telemetry';

const RateChart = lazy(() => import('./RateChart'));

export function SampleState({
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
          ? query.data
            ? 'staleMeasurement'
            : 'measurementUnavailable'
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
  const {
    query,
    adapters,
    current,
    select,
    points,
    selectionRequired,
    selectedUnavailable,
  } = useAdapterRates();
  const [minutes, setMinutes] = useState(5);
  const locale = i18n.language;
  const lastPoint = points.at(-1)?.at;
  const visible =
    overview || lastPoint === undefined
      ? points
      : points.filter((point) => point.at >= lastPoint - minutes * 60_000);
  return (
    <section className="measurement-panel" aria-label={t('liveTraffic')}>
      <div className="measurement-heading">
        <h2>{t('liveTraffic')}</h2>
        {adapters.length > 0 && (
          <div className="page-actions">
            <select
              aria-label={t('adapter')}
              value={current?.id ?? ''}
              onChange={(event) => select(event.target.value)}
            >
              {!current && (
                <option value="" disabled>
                  {t('selectAdapter')}
                </option>
              )}
              {adapters.map((row) => (
                <option key={row.id} value={row.id}>
                  {row.name}
                </option>
              ))}
            </select>
            {!overview && (
              <select
                aria-label={t('usageRange')}
                value={minutes}
                onChange={(event) => setMinutes(Number(event.target.value))}
              >
                {[1, 5, 15].map((value) => (
                  <option key={value} value={value}>
                    {t('liveMinutes', { count: value })}
                  </option>
                ))}
              </select>
            )}
          </div>
        )}
      </div>
      <SampleState query={query} source={query.data?.adapterStatus} />
      {query.data?.adapterStatus === 'ready' &&
        (selectionRequired || selectedUnavailable) && (
          <p className="measurement-state" role="status">
            {t(
              selectedUnavailable
                ? 'selectedAdapterUnavailable'
                : 'multipleDefaultRoutes',
            )}
          </p>
        )}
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
      {visible.length > 1 && (
        <>
          <div className="rate-legend">
            <span>{t('download')}</span>
            <span>{t('upload')}</span>
          </div>
          <Suspense fallback={<p>{t('working')}</p>}>
            <RateChart points={visible} />
          </Suspense>
        </>
      )}
    </section>
  );
}
