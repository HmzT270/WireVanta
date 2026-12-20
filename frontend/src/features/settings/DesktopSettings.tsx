import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { requestNative } from '../../core/bridge';

const desktopOptions = z.object({
  closeToTray: z.boolean(),
  startupAvailable: z.boolean(),
  startupEnabled: z.boolean(),
  outcome: z.enum(['ok', 'startup-unavailable', 'file-error']),
});
export function DesktopSettings() {
  const { t } = useTranslation();
  const cache = useQueryClient();
  const query = useQuery({
    queryKey: ['desktop'],
    queryFn: ({ signal }) =>
      requestNative('desktop.get', desktopOptions, signal),
    retry: false,
  });
  const save = useMutation({
    mutationFn: (input: { closeToTray?: boolean; startupEnabled?: boolean }) =>
      requestNative('desktop.save', desktopOptions, undefined, input),
    onSuccess: (data) => cache.setQueryData(['desktop'], data),
  });
  if (!query.data)
    return (
      <section className="settings desktop-settings">
        <h2>{t('desktopSettings')}</h2>
        <p role="status">{t(query.isPending ? 'working' : 'unavailable')}</p>
      </section>
    );
  return (
    <section className="settings desktop-settings">
      <h2>{t('desktopSettings')}</h2>
      <label className="setting-row">
        <span>{t('closeToTray')}</span>
        <input
          type="checkbox"
          role="switch"
          className="switch-control"
          checked={query.data.closeToTray}
          aria-disabled={save.isPending || undefined}
          onChange={(event) =>
            !save.isPending &&
            save.mutate({ closeToTray: event.target.checked })
          }
        />
      </label>
      <label className="setting-row">
        <span>{t('startupWithWindows')}</span>
        <input
          type="checkbox"
          role="switch"
          className="switch-control"
          checked={query.data.startupEnabled}
          disabled={!query.data.startupAvailable}
          aria-disabled={save.isPending || undefined}
          onChange={(event) =>
            !save.isPending &&
            save.mutate({ startupEnabled: event.target.checked })
          }
        />
      </label>
      {(!query.data.startupAvailable ||
        query.data.outcome === 'startup-unavailable') && (
        <p>{t('startupUnavailable')}</p>
      )}
      {(save.isError || query.data.outcome === 'file-error') && (
        <p role="status">{t('desktopSaveError')}</p>
      )}
    </section>
  );
}
