import { useMutation, useQuery } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';

const reply = z.object({
  outcome: z.enum([
    'eligible',
    'sign-in-required',
    'member',
    'unavailable',
    'cancelled',
    'busy',
    'unconfirmed',
  ]),
  serviceState: z
    .enum(['not-installed', 'stopped', 'starting', 'running', 'unknown'])
    .optional(),
});
const outcomeText = {
  eligible: 'readersExplanation',
  'sign-in-required': 'readersSignIn',
  member: 'readersAlreadyMember',
  unavailable: 'readersUnavailable',
  cancelled: 'readersCancelled',
  busy: 'readersBusy',
  unconfirmed: 'readersUnconfirmed',
} as const;

export function DesktopReaders({ fallback }: { fallback: ReactNode }) {
  const { t } = useTranslation();
  const query = useQuery({
    queryKey: ['desktop', 'readers'],
    queryFn: ({ signal }) => requestNative('desktop.readers', reply, signal),
    retry: false,
    refetchInterval: 4000,
  });
  const approval = useMutation({
    mutationFn: () => requestNative('desktop.readers.request', reply),
    onSettled: () => void query.refetch(),
  });
  const outcome = query.data?.outcome;
  const displayed =
    outcome === 'sign-in-required'
      ? outcome
      : approval.data?.outcome === 'sign-in-required' &&
          query.dataUpdatedAt > approval.submittedAt
        ? outcome
        : (approval.data?.outcome ?? outcome);
  if (displayed !== 'sign-in-required') {
    const service = query.data?.serviceState;
    if (service === 'not-installed') {
      return (
        <>
          <h2>{t('serviceNotInstalled')}</h2>
          <p>{t('serviceNotInstalledHint')}</p>
        </>
      );
    }
    if (service === 'stopped' || service === 'starting') {
      return (
        <>
          <h2>{t(service)}</h2>
          <p>{t(service === 'stopped' ? 'serviceStoppedHint' : 'working')}</p>
        </>
      );
    }
    if (outcome !== 'eligible' && !approval.data && !approval.isError)
      return fallback;
  }
  return (
    <section className="reader-access" aria-labelledby="readers-title">
      <h2 id="readers-title">{t('readersTitle')}</h2>
      {displayed && <p role="status">{t(outcomeText[displayed])}</p>}
      {approval.isError && <p role="status">{t('readersUnconfirmed')}</p>}
      {outcome === 'eligible' && displayed !== 'sign-in-required' && (
        <button
          type="button"
          className="action-button"
          data-intent="primary"
          aria-disabled={approval.isPending || undefined}
          onClick={() => !approval.isPending && approval.mutate()}
        >
          {t(approval.isPending ? 'waitingForApproval' : 'readersRequest')}
        </button>
      )}
    </section>
  );
}
