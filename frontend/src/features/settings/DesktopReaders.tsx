import { useMutation, useQuery } from '@tanstack/react-query';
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

export function DesktopReaders() {
  const { t } = useTranslation();
  const query = useQuery({
    queryKey: ['desktop', 'readers'],
    queryFn: ({ signal }) => requestNative('desktop.readers', reply, signal),
    retry: false,
  });
  const approval = useMutation({
    mutationFn: () => requestNative('desktop.readers.request', reply),
    onSettled: () => void query.refetch(),
  });
  const outcome = query.data?.outcome;
  if (
    outcome !== 'eligible' &&
    outcome !== 'sign-in-required' &&
    !approval.data &&
    !approval.isError
  )
    return null;
  const displayed =
    outcome === 'sign-in-required'
      ? outcome
      : (approval.data?.outcome ?? outcome);
  return (
    <section className="measurement-panel" aria-labelledby="readers-title">
      <h2 id="readers-title">{t('readersTitle')}</h2>
      {displayed && <p role="status">{t(outcomeText[displayed])}</p>}
      {approval.isError && <p role="status">{t('readersUnconfirmed')}</p>}
      {outcome === 'eligible' && displayed !== 'sign-in-required' && (
        <button
          type="button"
          className="action-button"
          data-intent="primary"
          disabled={approval.isPending}
          onClick={() => approval.mutate()}
        >
          {t(approval.isPending ? 'waitingForApproval' : 'readersRequest')}
        </button>
      )}
    </section>
  );
}
