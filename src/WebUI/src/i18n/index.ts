import i18n from "i18next";
import LanguageDetector from "i18next-browser-languagedetector";
import { initReactI18next } from "react-i18next";
import de from "@/locales/de.json";
import en from "@/locales/en.json";

/** Languages of the web UI. The first language is the default and the fallback language. */
export const supportedLanguages = ["en", "de"] as const;

/** A language code of the web UI. */
export type SupportedLanguage = (typeof supportedLanguages)[number];

/** The language that the web UI uses when it cannot find a supported language. */
export const defaultLanguage: SupportedLanguage = "en";

/** Names of the languages in their own language, for the language switch. */
export const languageNames: Record<SupportedLanguage, string> = {
  en: "English",
  de: "Deutsch",
};

/** The URL query parameter that selects the language, for example `?lang=de`. */
export const languageQueryParameter = "lang";

/** The local storage key for the language that the user selected with the language switch. */
export const languageStorageKey = "docentric-e-invoice-validator.language";

// Screen readers and the browser spell checker use the lang attribute of the page.
i18n.on("languageChanged", () => {
  document.documentElement.lang = i18n.resolvedLanguage ?? defaultLanguage;
});

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: {
      en: { translation: en },
      de: { translation: de },
    },
    supportedLngs: supportedLanguages,
    fallbackLng: defaultLanguage,
    load: "languageOnly",
    interpolation: {
      // React escapes the rendered text.
      escapeValue: false,
    },
    detection: {
      order: ["querystring", "localStorage", "navigator"],
      lookupQuerystring: languageQueryParameter,
      lookupLocalStorage: languageStorageKey,
      // Store only a language that the user selects with the language switch, not a detected language.
      caches: [],
    },
  });

export default i18n;
