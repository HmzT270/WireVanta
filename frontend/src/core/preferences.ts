import { create } from 'zustand';
import { z } from 'zod';

export const themes = ['dark', 'light', 'system'] as const;
export const languages = ['en', 'de', 'tr'] as const;
export const sensitivities = ['low', 'normal', 'high'] as const;
type Theme = (typeof themes)[number];
type Language = (typeof languages)[number];

const storageKey = 'wirevanta.preferences';
const schema = z.object({
  theme: z.enum(themes),
  language: z.enum(languages),
  nativeAlerts: z.boolean().default(false),
  anomalySensitivity: z.enum(sensitivities).default('normal'),
});
const defaults: z.infer<typeof schema> = {
  theme: 'dark',
  language: 'en',
  nativeAlerts: false,
  anomalySensitivity: 'normal',
};

function readPreferences() {
  const supplied = (window as Window & { wirevantaInitialLocale?: unknown })
    .wirevantaInitialLocale;
  const fallback =
    typeof supplied === 'string' && isLanguage(supplied)
      ? { ...defaults, language: supplied }
      : defaults;
  try {
    const raw = localStorage.getItem(storageKey);
    return raw ? schema.parse(JSON.parse(raw)) : fallback;
  } catch {
    return fallback;
  }
}

interface Preferences extends z.infer<typeof schema> {
  patch(changes: Partial<z.infer<typeof schema>>): void;
}

export const usePreferences = create<Preferences>((set) => ({
  ...readPreferences(),
  patch(changes) {
    set((state) => {
      const preferences = {
        theme: changes.theme ?? state.theme,
        language: changes.language ?? state.language,
        nativeAlerts: changes.nativeAlerts ?? state.nativeAlerts,
        anomalySensitivity:
          changes.anomalySensitivity ?? state.anomalySensitivity,
      };
      try {
        localStorage.setItem(storageKey, JSON.stringify(preferences));
      } catch {
        /* Keep the session choice. */
      }
      return preferences;
    });
  },
}));

export function isTheme(value: string): value is Theme {
  return themes.some((theme) => theme === value);
}
export function isLanguage(value: string): value is Language {
  return languages.some((language) => language === value);
}
