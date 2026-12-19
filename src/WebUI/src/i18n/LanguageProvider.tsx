import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";

import { I18nContext, type I18nContextValue } from "@/i18n/LanguageContext";
import {
  translations,
  type LanguageCode,
  type TranslationKey,
  type TranslationParams,
} from "@/i18n/translations";

const storageKey = "einvoice-validator.language";

/**
 * Returns the language of the browser, or English for any other language.
 */
const detectBrowserLanguage = (): LanguageCode =>
  window.navigator.language.toLowerCase().startsWith("de") ? "de" : "en";

/**
 * Returns the language given in the "lang" query string of the page, or null when it is absent.
 * This makes a link to one language possible, for example when testing the user interface.
 */
const readUrlLanguage = (): LanguageCode | null => {
  const parameter = new URL(window.location.href).searchParams.get("lang");

  return parameter === "de" || parameter === "en" ? parameter : null;
};

/**
 * Returns the language stored by an earlier visit, or null when nothing was stored.
 */
const readStoredLanguage = (): LanguageCode | null => {
  const stored = window.localStorage.getItem(storageKey);

  return stored === "de" || stored === "en" ? stored : null;
};

/**
 * Provides the translated texts and the selected language to the whole application.
 */
const LanguageProvider = ({ children }: { children: ReactNode }) => {
  const [language, setLanguage] = useState<LanguageCode>(
    () => readUrlLanguage() ?? readStoredLanguage() ?? detectBrowserLanguage(),
  );

  useEffect(() => {
    window.localStorage.setItem(storageKey, language);
    document.documentElement.lang = language;
  }, [language]);

  const t = useCallback(
    (key: TranslationKey, params?: TranslationParams): string => {
      const text: string = translations[language][key];

      if (!params) {
        return text;
      }

      return text.replace(/\{(\w+)\}/g, (_match: string, name: string) => String(params[name] ?? ""));
    },
    [language],
  );

  const value = useMemo<I18nContextValue>(() => ({ language, setLanguage, t }), [language, t]);

  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>;
};

export { LanguageProvider };
