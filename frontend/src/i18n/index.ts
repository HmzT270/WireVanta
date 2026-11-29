import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import { usePreferences } from '../core/preferences';
import de from './locales/de.json';
import en from './locales/en.json';
import tr from './locales/tr.json';

export const localization = i18n.use(initReactI18next).init({
  resources: {
    en: { translation: en },
    de: { translation: de },
    tr: { translation: tr },
  },
  lng: usePreferences.getState().language,
  fallbackLng: 'en',
  interpolation: { escapeValue: false },
});
export { i18n };
