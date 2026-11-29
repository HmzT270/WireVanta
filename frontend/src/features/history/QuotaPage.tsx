import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { requestNative } from '../../core/bridge';
import { formatBytes, useTelemetry } from '../traffic/telemetry';
import {
  quotaPolicy,
  quotaSchema,
  useQuota,
  type QuotaInfo,
  type QuotaPolicy,
} from './history';

const gib = 1024 ** 3;
const schedules = ['daily', 'weekly', 'monthly', 'custom'] as const;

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

function dateInput(value?: string) {
  if (!value || value === '0') return '';
  const date = new Date(Number(value));
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000)
    .toISOString()
    .slice(0, 16);
}

function QuotaForm({ policy }: { policy?: QuotaPolicy | null }) {
  const { t } = useTranslation();
  const cache = useQueryClient();
  const adapters = (useTelemetry().data?.adapters ?? []).filter(
    (item) => item.kind !== 'Loopback',
  );
  const [adapterId, select] = useState(policy?.adapterId ?? '');
  const [limit, setLimit] = useState(
    policy ? String(Number(policy.limitBytes) / gib) : '',
  );
  const [schedule, chooseSchedule] = useState<QuotaPolicy['schedule']>(
    policy?.schedule ?? 'monthly',
  );
  const [billDay, setBillDay] = useState(policy?.billDay ?? 1);
  const [start, setStart] = useState(dateInput(policy?.customStartUtcMs));
  const [end, setEnd] = useState(dateInput(policy?.customEndUtcMs));
  const [validation, showValidation] = useState(false);
  const timeZone =
    policy?.timeZone ?? Intl.DateTimeFormat().resolvedOptions().timeZone;
  const save = useMutation({
    mutationFn: (input: QuotaPolicy) =>
      requestNative('quota.save', quotaSchema, undefined, input),
    onSuccess: async (data) => {
      cache.setQueryData(['quota'], data);
      await cache.invalidateQueries({ queryKey: ['quota'] });
    },
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const values = quotaPolicy.safeParse({
      adapterId,
      limitBytes: String(Math.round(Number(limit) * gib)),
      schedule,
      billDay,
      timeZone,
      customStartUtcMs:
        schedule === 'custom' ? String(new Date(start).getTime()) : '0',
      customEndUtcMs:
        schedule === 'custom' ? String(new Date(end).getTime()) : '0',
      revision: policy?.revision ?? '0',
    });
    showValidation(!values.success);
    if (values.success) save.mutate(values.data);
  }

  return (
    <form className="settings" onSubmit={submit}>
      <h2>{t('quotaSettings')}</h2>
      <label className="setting-row quota-field">
        <span>{t('adapter')}</span>
        <select
          value={adapterId}
          required
          onChange={(event) => select(event.target.value)}
        >
          <option value="">{t('selectAdapter')}</option>
          {adapterId && !adapters.some((item) => item.id === adapterId) && (
            <option value={adapterId}>{t('measurementUnavailable')}</option>
          )}
          {adapters.map((item) => (
            <option key={item.id} value={item.id}>
              {item.name}
            </option>
          ))}
        </select>
      </label>
      <label className="setting-row quota-field">
        <span>{t('quotaLimitGiB')}</span>
        <input
          type="number"
          required
          min="0.01"
          max="8000000"
          step="any"
          value={limit}
          onChange={(event) => setLimit(event.target.value)}
        />
      </label>
      <label className="setting-row quota-field">
        <span>{t('quotaSchedule')}</span>
        <select
          value={schedule}
          onChange={(event) =>
            chooseSchedule(event.target.value as QuotaPolicy['schedule'])
          }
        >
          {schedules.map((key) => (
            <option key={key} value={key}>
              {t(key)}
            </option>
          ))}
        </select>
      </label>
      {schedule === 'monthly' && (
        <label className="setting-row quota-field">
          <span>{t('billDay')}</span>
          <input
            type="number"
            min={1}
            max={31}
            required
            value={billDay}
            onChange={(event) => setBillDay(Number(event.target.value))}
          />
        </label>
      )}
      {schedule === 'custom' && (
        <>
          <label className="setting-row quota-field">
            <span>{t('quotaStart')}</span>
            <input
              type="datetime-local"
              step={900}
              required
              value={start}
              onChange={(event) => setStart(event.target.value)}
            />
          </label>
          <label className="setting-row quota-field">
            <span>{t('quotaEnd')}</span>
            <input
              type="datetime-local"
              step={900}
              required
              value={end}
              onChange={(event) => setEnd(event.target.value)}
            />
          </label>
        </>
      )}
      <p>{t('quotaZone', { timeZone })}</p>
      <button className="action-button" type="submit" disabled={save.isPending}>
        {t('saveQuota')}
      </button>
      {(validation || save.error?.message === 'INVALID_ARGUMENT') && (
        <p role="status">{t('invalidInput')}</p>
      )}
      {save.error?.message === 'CONFLICT' && (
        <p role="status">{t('quotaConflict')}</p>
      )}
      {save.isError &&
        !['CONFLICT', 'INVALID_ARGUMENT'].includes(save.error.message) && (
          <p role="status">{t('unavailable')}</p>
        )}
    </form>
  );
}

export function QuotasPage() {
  const { t } = useTranslation();
  const quota = useQuota();
  return (
    <>
      <h1>{t('quotas')}</h1>
      {quota.isError ? (
        <p role="status">{t('unavailable')}</p>
      ) : quota.isPending ? (
        <p role="status">{t('working')}</p>
      ) : (
        <>
          <QuotaCard quota={quota.data} />
          <QuotaForm
            key={quota.data.policy?.revision ?? '0'}
            policy={quota.data.policy}
          />
        </>
      )}
    </>
  );
}
