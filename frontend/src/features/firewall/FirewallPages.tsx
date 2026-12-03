import { useMutation, useQuery } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';
import { DataTable } from '../../shared/ui/DataTable';

const rule = z.object({
  id: z.string().regex(/^[0-9a-f]{32}$/),
  name: z.string(),
  enabled: z.boolean(),
});
const view = z.object({
  status: z.enum(['ready', 'unavailable', 'policy-restricted']),
  canModify: z.boolean(),
  rules: z.array(rule).max(200),
  applications: z
    .array(
      z.object({
        processId: z.number().int().positive(),
        name: z.string(),
        createdFileTime: z.string().regex(/^[1-9][0-9]{0,18}$/),
      }),
    )
    .max(200)
    .default([]),
});
const result = z.object({
  outcome: z.enum([
    'verified',
    'cancelled',
    'unavailable',
    'conflict',
    'policy-restricted',
    'rolled-back',
    'needs-reconciliation',
    'unconfirmed',
  ]),
});
const outcomeKeys = {
  verified: 'firewallVerified',
  cancelled: 'firewallCancelled',
  unavailable: 'unavailable',
  conflict: 'firewallConflict',
  'policy-restricted': 'firewallPolicyRestricted',
  'rolled-back': 'firewallRolledBack',
  'needs-reconciliation': 'firewallUnconfirmed',
  unconfirmed: 'firewallUnconfirmed',
} as const;
const securityView = z.object({
  events: z
    .array(
      z.object({
        kind: z.enum(['application', 'device', 'firewall', 'anomaly']),
        label: z.string(),
        observedUtcMs: z.string().regex(/^\d{1,14}$/),
      }),
    )
    .max(50),
});
type FirewallTarget = { enable: boolean } & (
  { processId: number; createdFileTime: string } | { ruleId: string }
);

function useFirewall() {
  return useQuery({
    queryKey: ['firewall'],
    queryFn: ({ signal }) => requestNative('firewall.get', view, signal),
    retry: false,
    refetchInterval: 3000,
  });
}

export function FirewallPage() {
  const { t } = useTranslation();
  const query = useFirewall();
  const [target, chooseTarget] = useState('');
  const cancellation = useRef<AbortController>(null);
  const change = useMutation({
    mutationFn: async (target: FirewallTarget) => {
      const controller = new AbortController();
      cancellation.current = controller;
      try {
        return await requestNative(
          'firewall.request',
          result,
          controller.signal,
          target,
        );
      } finally {
        cancellation.current = null;
      }
    },
    onSettled: () => void query.refetch(),
  });
  const applications = query.data?.applications ?? [];
  const identity = (item: (typeof applications)[number]) =>
    `${item.processId}:${item.createdFileTime}`;
  const selected = applications.find((item) => identity(item) === target);
  const allowed = query.data?.canModify && !query.isError;
  const canAct = allowed && !change.isPending;
  return (
    <>
      <h1>{t('firewall')}</h1>
      <section className="measurement-panel">
        <h2>{t('outboundBlockTitle')}</h2>
        <p>{t('firewallScope')}</p>
        {query.isPending && <p role="status">{t('working')}</p>}
        {query.isError || query.data?.status === 'unavailable' ? (
          <p role="status">{t('unavailable')}</p>
        ) : query.data?.status === 'policy-restricted' ? (
          <p role="status">{t('firewallPolicyRestricted')}</p>
        ) : query.data && !allowed ? (
          <p role="status">{t('firewallReadOnly')}</p>
        ) : null}
        <div className="measurement-filters">
          <label className="measurement-filter">
            {t('application')}
            <select
              data-firewall-candidates
              value={selected ? target : ''}
              disabled={!canAct || applications.length === 0}
              onChange={(event) => chooseTarget(event.target.value)}
            >
              <option value="">{t('chooseProcess')}</option>
              {applications.map((item) => (
                <option
                  key={identity(item)}
                  value={identity(item)}
                  data-process-id={item.processId}
                >
                  {item.name} · {item.processId}
                </option>
              ))}
            </select>
          </label>
          <button
            className="action-button"
            type="button"
            disabled={!canAct || !selected}
            onClick={() =>
              selected &&
              change.mutate({
                enable: true,
                processId: selected.processId,
                createdFileTime: selected.createdFileTime,
              })
            }
          >
            {t('blockOutbound')}
          </button>
        </div>
        {allowed && applications.length === 0 && (
          <p role="status">{t('noFirewallApplications')}</p>
        )}
        {change.isPending && (
          <div className="measurement-filters">
            <p role="status">{t('awaitingApproval')}</p>
            <button
              type="button"
              className="action-button"
              onClick={() => cancellation.current?.abort()}
            >
              {t('cancelFirewall')}
            </button>
          </div>
        )}
        {change.data && (
          <p role="status">{t(outcomeKeys[change.data.outcome])}</p>
        )}
        {change.isError && (
          <p role="status">
            {t(
              change.error.name === 'AbortError'
                ? 'firewallCancellationRequested'
                : change.error.message === 'CONFLICT'
                  ? 'firewallConflict'
                  : change.error.message === 'PERMISSION_REQUIRED'
                    ? 'permissionRequired'
                    : 'firewallUnconfirmed',
            )}
          </p>
        )}
      </section>
      {query.data?.rules.length ? (
        <section className="firewall-rules" aria-label={t('managedRules')}>
          <h2>{t('managedRules')}</h2>
          <DataTable<z.infer<typeof rule>>
            data={query.data.rules}
            label={t('managedRules')}
            getRowId={(row) => row.id}
            columns={[
              { accessorKey: 'name', header: t('application') },
              {
                accessorKey: 'enabled',
                header: t('connectionState'),
                cell: ({ row }) =>
                  t(row.original.enabled ? 'outboundBlocked' : 'ruleDisabled'),
              },
              {
                id: 'change',
                header: t('ruleAction'),
                cell: ({ row }) => (
                  <button
                    className="action-button"
                    disabled={!canAct}
                    type="button"
                    onClick={() =>
                      change.mutate({
                        enable: !row.original.enabled,
                        ruleId: row.original.id,
                      })
                    }
                  >
                    {t(row.original.enabled ? 'disableBlock' : 'blockOutbound')}
                  </button>
                ),
              },
            ]}
          />
        </section>
      ) : null}
    </>
  );
}

export function SecurityPage() {
  const { t, i18n } = useTranslation();
  const query = useFirewall();
  const activity = useQuery({
    queryKey: ['security'],
    queryFn: ({ signal }) =>
      requestNative('security.get', securityView, signal),
    refetchInterval: 10000,
    retry: false,
  });
  const clock = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: 'short',
    timeStyle: 'short',
  });
  return (
    <>
      <h1>{t('security')}</h1>
      <section className="settings">
        <h2>{t('firewall')}</h2>
        <dl className="details">
          <div>
            <dt>{t('managedRules')}</dt>
            <dd className="mono">{query.data?.rules.length ?? '—'}</dd>
          </div>
          <div>
            <dt>{t('outboundBlockTitle')}</dt>
            <dd className="mono">
              {query.data?.rules.filter((row) => row.enabled).length ?? '—'}
            </dd>
          </div>
        </dl>
        <p>{t('securityScope')}</p>
      </section>
      <section className="firewall-rules">
        <h2>{t('recentSecurity')}</h2>
        {activity.isPending && <p>{t('working')}</p>}
        {activity.isError && <p>{t('unavailable')}</p>}
        {activity.data?.events.length ? (
          <DataTable
            data={activity.data.events}
            label={t('recentSecurity')}
            columns={[
              {
                accessorKey: 'observedUtcMs',
                header: t('update'),
                cell: ({ row }) =>
                  clock.format(Number(row.original.observedUtcMs)),
              },
              {
                accessorKey: 'kind',
                header: t('event'),
                cell: ({ row }) =>
                  t(
                    row.original.kind === 'application'
                      ? 'firstApplication'
                      : row.original.kind === 'device'
                        ? 'firstDevice'
                        : row.original.kind === 'anomaly'
                          ? 'usageAnomalies'
                          : 'firewall',
                  ),
              },
              {
                accessorKey: 'label',
                header: t('connectionState'),
                cell: ({ row }) =>
                  row.original.kind === 'firewall'
                    ? t(
                        outcomeKeys[
                          row.original.label as keyof typeof outcomeKeys
                        ] ?? 'firewallUnconfirmed',
                      )
                    : row.original.label || '—',
              },
            ]}
          />
        ) : activity.data ? (
          <p>{t('noSecurityEvents')}</p>
        ) : null}
      </section>
    </>
  );
}
