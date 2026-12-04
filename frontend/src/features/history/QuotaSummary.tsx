import { useTranslation } from 'react-i18next';
import { formatBytes } from '../traffic/telemetry';
import { useQuota, type QuotaInfo } from './history';

export function QuotaCard({ quota }: { quota: QuotaInfo }) {
  const { t, i18n } = useTranslation();
  if (!quota.policy) return null;
  const used = quota.usedBytes;
  const limit = quota.policy.limitBytes;
  const ratio = used === undefined ? undefined : Number(used) / Number(limit);
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: 'medium' });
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
      </div>
      {ratio !== undefined && (
        <progress
          value={Math.min(1, ratio)}
          max={1}
          aria-label={t('quotaUsage')}
        />
      )}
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
    </section>
  );
}

export function DashboardQuota() {
  const query = useQuota();
  return query.data?.policy ? <QuotaCard quota={query.data} /> : null;
}
