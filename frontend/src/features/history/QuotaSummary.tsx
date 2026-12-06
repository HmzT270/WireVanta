import { useTranslation } from 'react-i18next';
import { formatBytes } from '../traffic/telemetry';
import { useQuota, type QuotaInfo } from './history';

export function QuotaCard({ quota }: { quota: QuotaInfo }) {
  const { t, i18n } = useTranslation();
  if (!quota.policy) return null;
  const used = quota.usedBytes;
  const limit = quota.policy.limitBytes;
  const ratio =
    used === undefined || Number(limit) === 0
      ? undefined
      : Number(used) / Number(limit);
  const remaining =
    used === undefined ? undefined : BigInt(limit) - BigInt(used);
  const percentage =
    ratio === undefined
      ? undefined
      : new Intl.NumberFormat(i18n.language, {
          style: 'percent',
          maximumFractionDigits: 1,
        }).format(ratio);
  const date = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: 'medium',
    timeStyle: 'short',
    timeZone: 'UTC',
  });
  return (
    <section className="measurement-panel quota-card">
      <h2>{t('quotaUsage')}</h2>
      <p>{t('quotaScope')}</p>
      <div className="metric-grid">
        <div>
          <span>{t('usedBytes')}</span>
          <strong className="mono">{formatBytes(used, i18n.language)}</strong>
        </div>
        <div>
          <span>{t('quotaLimit')}</span>
          <strong className="mono">{formatBytes(limit, i18n.language)}</strong>
        </div>
        <div>
          <span>{t('quotaRemaining')}</span>
          <strong className="mono">
            {formatBytes(
              remaining === undefined
                ? undefined
                : String(remaining > 0n ? remaining : 0n),
              i18n.language,
            )}
          </strong>
        </div>
      </div>
      {ratio !== undefined && (
        <div className="quota-progress">
          <progress
            value={Math.min(1, ratio)}
            max={1}
            aria-label={t('quotaUsage')}
            aria-valuetext={percentage}
          />
          <p>{t('quotaUsedPercentage', { percentage })}</p>
        </div>
      )}
      <div className="quota-period">
        {quota.periodStartUtcMs && quota.periodEndUtcMs ? (
          <p>
            {t('quotaPeriod', {
              start: date.format(Number(quota.periodStartUtcMs)),
              end: date.format(Number(quota.periodEndUtcMs)),
            })}
          </p>
        ) : (
          <p>{t('noQuotaPeriod')}</p>
        )}
        <p>{t('quotaZone', { timeZone: quota.policy.timeZone })}</p>
        {quota.thresholds.length > 0 && (
          <p>{t('quotaThreshold', { percent: quota.thresholds.at(-1) })}</p>
        )}
        {quota.projectedBytes !== undefined && (
          <p>
            {t('quotaProjection', {
              bytes: formatBytes(quota.projectedBytes, i18n.language),
            })}
          </p>
        )}
      </div>
    </section>
  );
}

export function DashboardQuota() {
  const query = useQuota();
  return query.data?.policy ? <QuotaCard quota={query.data} /> : null;
}
