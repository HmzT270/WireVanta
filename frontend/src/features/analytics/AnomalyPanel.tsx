import { useMutation, useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';
import { sensitivities, usePreferences } from '../../core/preferences';
import { DataTable } from '../../shared/ui/DataTable';
import { formatBytes } from '../traffic/telemetry';

const anomaly = z.object({
  id: z.string().regex(/^[0-9A-F]{64}$/),
  adapterName: z.string(),
  startUtcMs: z.string().regex(/^\d{1,14}$/),
  measuredBytes: z.string().regex(/^\d{1,19}$/),
  averageBytes: z.number().nonnegative(),
  deviationBytes: z.number().nonnegative(),
  baselineMinutes: z.number().int().min(30).max(60),
  score: z.number().min(3),
  dismissed: z.boolean(),
});
const response = z.object({ events: z.array(anomaly).max(100) });
const feedback = z.object({ outcome: z.enum(['dismissed', 'restored']) });

export function AnomalyPanel() {
  const { t, i18n } = useTranslation();
  const sensitivity = usePreferences((state) => state.anomalySensitivity);
  const patch = usePreferences((state) => state.patch);
  const query = useQuery({
    queryKey: ['anomalies', sensitivity],
    queryFn: ({ signal }) =>
      requestNative('analytics.anomalies', response, signal, { sensitivity }),
    refetchInterval: 30000,
    retry: false,
  });
  const mark = useMutation({
    mutationFn: ({ id, dismissed }: { id: string; dismissed: boolean }) =>
      requestNative('analytics.feedback', feedback, undefined, {
        id,
        dismissed,
      }),
    onSuccess: () => void query.refetch(),
  });
  const date = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: 'short',
    timeStyle: 'short',
  });
  const number = new Intl.NumberFormat(i18n.language, {
    maximumFractionDigits: 1,
  });
  return (
    <section
      className="measurement-panel anomaly-panel"
      aria-label={t('usageAnomalies')}
    >
      <div className="measurement-heading">
        <h2>{t('usageAnomalies')}</h2>
        <select
          value={sensitivity}
          aria-label={t('alertSensitivity')}
          onChange={(event) => {
            const value = sensitivities.find(
              (item) => item === event.target.value,
            );
            if (value) patch({ anomalySensitivity: value });
          }}
        >
          {sensitivities.map((level) => (
            <option key={level} value={level}>
              {t(`sensitivity.${level}`)}
            </option>
          ))}
        </select>
      </div>
      <p>{t('anomalyScope')}</p>
      {query.isPending && <p role="status">{t('working')}</p>}
      {(query.isError || mark.isError) && (
        <p role="status">{t('unavailable')}</p>
      )}
      {query.data?.events.length ? (
        <DataTable
          data={query.data.events}
          label={t('usageAnomalies')}
          getRowId={(row) => row.id}
          columns={[
            {
              accessorKey: 'startUtcMs',
              header: t('eventTime'),
              cell: ({ row }) => date.format(Number(row.original.startUtcMs)),
            },
            { accessorKey: 'adapterName', header: t('adapter') },
            {
              accessorKey: 'measuredBytes',
              header: t('observedUsage'),
              meta: { numeric: true },
              cell: ({ row }) =>
                formatBytes(row.original.measuredBytes, i18n.language),
            },
            {
              accessorKey: 'averageBytes',
              header: t('baselineAverage'),
              cell: ({ row }) =>
                `${formatBytes(row.original.averageBytes, i18n.language)} · ${t('baselineSamples', { count: row.original.baselineMinutes })}`,
            },
            {
              accessorKey: 'score',
              header: t('deviationScore'),
              meta: { numeric: true },
              cell: ({ row }) => number.format(row.original.score),
            },
            {
              id: 'feedback',
              header: t('ruleAction'),
              cell: ({ row }) => (
                <button
                  type="button"
                  className="action-button"
                  aria-disabled={mark.isPending || undefined}
                  onClick={() =>
                    !mark.isPending &&
                    mark.mutate({
                      id: row.original.id,
                      dismissed: !row.original.dismissed,
                    })
                  }
                >
                  {t(
                    row.original.dismissed
                      ? 'restoreAnomaly'
                      : 'dismissAnomaly',
                  )}
                </button>
              ),
            },
          ]}
        />
      ) : query.data ? (
        <p>{t('noAnomalies')}</p>
      ) : null}
    </section>
  );
}
