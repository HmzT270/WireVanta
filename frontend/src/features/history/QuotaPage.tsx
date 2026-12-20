import { PageHeader } from '../../shared/ui/PageHeader';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { requestNative } from '../../core/bridge';
import { useTelemetry } from '../traffic/telemetry';
import {
  quotaPolicy,
  quotaSchema,
  useQuota,
  type QuotaPolicy,
} from './history';
import { QuotaCard } from './QuotaSummary';

const gib = 1024 ** 3;
const schedules = ['daily', 'weekly', 'monthly', 'custom'] as const;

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
    if (values.success && !save.isPending) save.mutate(values.data);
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
      <button
        className="action-button"
        type="submit"
        aria-disabled={save.isPending || undefined}
      >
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
      <PageHeader title={t('quotas')} />
      {quota.isError ? (
        <p role="status">{t('unavailable')}</p>
      ) : quota.isPending ? (
        <p role="status">{t('working')}</p>
      ) : (
        <div className="quota-layout">
          <QuotaCard quota={quota.data} />
          <QuotaForm
            key={quota.data.policy?.revision ?? '0'}
            policy={quota.data.policy}
          />
        </div>
      )}
    </>
  );
}
