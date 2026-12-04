import i18n, { type BackendModule } from 'i18next';
import { initReactI18next } from 'react-i18next';
import { isLanguage, languages, usePreferences } from '../core/preferences';

const dictionaries = {
  en: () => import('./locales/en.json'),
  de: () => import('./locales/de.json'),
  tr: () => import('./locales/tr.json'),
};

const packagedLocales: BackendModule = {
  type: 'backend',
  init() {},
  read(language, _namespace, callback) {
    if (!isLanguage(language)) {
      callback(new Error('Unsupported WireVanta locale.'), false);
      return;
    }
    void dictionaries[language]().then(
      ({ default: dictionary }) => callback(null, dictionary),
      (error: Error) => callback(error, false),
    );
  },
};

export const localization = i18n
  .use(packagedLocales)
  .use(initReactI18next)
  .init({
    lng: usePreferences.getState().language,
    supportedLngs: languages,
    fallbackLng: 'en',
    interpolation: { escapeValue: false },
  });
export { i18n };
