import { createContext, useContext } from "react";

import type { LanguageCode, TranslationKey, TranslationParams } from "@/i18n/translations";

/** Language values provided by the LanguageProvider to the components below it. */
interface I18nContextValue {
  /** Language currently shown in the user interface. */
  language: LanguageCode;
  /** Switches the user interface to the given language. */
  setLanguage: (language: LanguageCode) => void;
  /** Returns the text of the key in the current language, with {placeholders} replaced. */
  t: (key: TranslationKey, params?: TranslationParams) => string;
}

const I18nContext = createContext<I18nContextValue | null>(null);

/**
 * Returns the current language and the translation function of the surrounding LanguageProvider.
 */
const useI18n = (): I18nContextValue => {
  const value = useContext(I18nContext);

  if (!value) {
    throw new Error("useI18n requires a LanguageProvider.");
  }

  return value;
};

export { I18nContext, useI18n, type I18nContextValue };
