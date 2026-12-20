import { PageHeader } from '../../shared/ui/PageHeader';
import { StatusNotice } from '../../shared/ui/StatusNotice';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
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

export function useFirewall(enabled = true) {
  return useQuery({
    queryKey: ['firewall'],
    enabled,
    queryFn: ({ signal }) => requestNative('firewall.get', view, signal),
    retry: false,
    refetchInterval: 3000,
  });
}

export function useSecurityActivity(enabled = true) {
  return useQuery({
    queryKey: ['security'],
    enabled,
    queryFn: ({ signal }) =>
      requestNative('security.get', securityView, signal),
    refetchInterval: 10000,
    retry: false,
  });
}

export function FirewallPage() {
  const { t, i18n } = useTranslation();
  const query = useFirewall();
  const [target, chooseTarget] = useState('');
  const [filter, filterApplications] = useState('');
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
  const search = filter.trim().toLocaleLowerCase(i18n.language);
  const candidates = applications.filter((item) =>
    item.name.toLocaleLowerCase(i18n.language).includes(search),
  );
  const selected = candidates.find((item) => identity(item) === target);
  const allowed = query.data?.canModify && !query.isError;
  return (
    <>
      <PageHeader
        title={t('firewall')}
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
      <div className="firewall-layout">
        <section className="measurement-panel">
          <h2>{t('outboundBlockTitle')}</h2>
          <p>{t('firewallScope')}</p>
          {query.isPending && (
            <StatusNotice kind="loading" title={t('working')} />
          )}
          {query.isError || query.data?.status === 'unavailable' ? (
            <StatusNotice kind="error" title={t('unavailable')} />
          ) : query.data?.status === 'policy-restricted' ? (
            <StatusNotice
              kind="warning"
              title={t('firewallPolicyRestricted')}
            />
          ) : query.data && !allowed ? (
            <StatusNotice kind="unavailable" title={t('firewallReadOnly')} />
          ) : null}
          <div className="measurement-filters">
            {applications.length > 1 && (
              <label className="measurement-filter">
                {t('filterApplications')}
                <input
                  value={filter}
                  onChange={(event) => filterApplications(event.target.value)}
                />
              </label>
            )}
            <label className="measurement-filter">
              {t('application')}
              <select
                data-firewall-candidates
                value={selected ? target : ''}
                disabled={!allowed || candidates.length === 0}
                onChange={(event) => chooseTarget(event.target.value)}
              >
                <option value="">{t('chooseProcess')}</option>
                {candidates.map((item) => (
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
              data-intent="danger"
              type="button"
              disabled={!allowed || !selected}
              aria-disabled={change.isPending || undefined}
              onClick={() =>
                selected &&
                !change.isPending &&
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
            <StatusNotice kind="empty" title={t('noFirewallApplications')} />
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
        {query.data && (
          <section className="firewall-rules" aria-label={t('managedRules')}>
            <h2>{t('managedRules')}</h2>
            {query.data.rules.length ? (
              <DataTable<z.infer<typeof rule>>
                data={query.data.rules}
                label={t('managedRules')}
                getRowId={(row) => row.id}
                columns={[
                  { accessorKey: 'name', header: t('application') },
                  {
                    accessorKey: 'enabled',
                    header: t('connectionState'),
                    cell: ({ row }) => (
                      <span
                        className="status-label"
                        data-tone={row.original.enabled ? 'danger' : 'neutral'}
                      >
                        {t(
                          row.original.enabled
                            ? 'outboundBlocked'
                            : 'ruleDisabled',
                        )}
                      </span>
                    ),
                  },
                  {
                    id: 'change',
                    header: t('ruleAction'),
                    cell: ({ row }) => (
                      <button
                        className="action-button"
                        data-intent={
                          row.original.enabled ? undefined : 'danger'
                        }
                        disabled={!allowed}
                        aria-disabled={change.isPending || undefined}
                        type="button"
                        onClick={() =>
                          !change.isPending &&
                          change.mutate({
                            enable: !row.original.enabled,
                            ruleId: row.original.id,
                          })
                        }
                      >
                        {t(
                          row.original.enabled
                            ? 'disableBlock'
                            : 'blockOutbound',
                        )}
                      </button>
                    ),
                  },
                ]}
              />
            ) : (
              query.data.status === 'ready' && (
                <StatusNotice kind="empty" title={t('noManagedRules')} />
              )
            )}
          </section>
        )}
      </div>
    </>
  );
}

export function SecurityPage() {
  const { t, i18n } = useTranslation();
  const query = useFirewall();
  const activity = useSecurityActivity();
  const clock = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: 'short',
    timeStyle: 'short',
  });
  return (
    <>
      <PageHeader
        title={t('security')}
        actions={
          <Link className="action-button" to="/firewall">
            {t('managedRules')}
          </Link>
        }
      />
      <div className="security-layout">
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
        <section className="results-panel">
          <h2>{t('recentSecurity')}</h2>
          {activity.isPending && (
            <StatusNotice kind="loading" title={t('working')} />
          )}
          {activity.isError && (
            <StatusNotice kind="error" title={t('unavailable')} />
          )}
          {activity.data?.events.length ? (
            <DataTable
              data={activity.data.events}
              label={t('recentSecurity')}
              columns={[
                {
                  accessorKey: 'observedUtcMs',
                  header: t('eventTime'),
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
                  header: t('securityEventDetail'),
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
            <StatusNotice kind="empty" title={t('noSecurityEvents')} />
          ) : null}
        </section>
      </div>
    </>
  );
}
