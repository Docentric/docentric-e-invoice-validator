import { Button } from "@/components/ui/button";
import {
  languageNames,
  languageQueryParameter,
  languageStorageKey,
  supportedLanguages,
  type SupportedLanguage,
} from "@/i18n";
import { useTranslation } from "react-i18next";
import { useSearchParams } from "react-router-dom";

/**
 * Buttons that change the language of the web UI. The selected language is kept in the local storage of the browser.
 * @returns The language switch.
 */
const LanguageSwitch = () => {
  const { t, i18n } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();

  const selectLanguage = (language: SupportedLanguage) => {
    void i18n.changeLanguage(language);

    try {
      localStorage.setItem(languageStorageKey, language);
    } catch {
      // The browser can block the local storage. The language then applies only until the page reloads.
    }

    // The query parameter has priority over the stored language, so remove it to keep the selection after a reload.
    if (searchParams.has(languageQueryParameter)) {
      const nextSearchParams = new URLSearchParams(searchParams);
      nextSearchParams.delete(languageQueryParameter);
      setSearchParams(nextSearchParams, { replace: true });
    }
  };

  return (
    <div role="group" aria-label={t("language.switchLabel")} className="flex shrink-0 gap-1">
      {supportedLanguages.map((language) => (
        <Button
          key={language}
          variant={i18n.resolvedLanguage === language ? "default" : "outline"}
          size="sm"
          lang={language}
          aria-label={languageNames[language]}
          aria-pressed={i18n.resolvedLanguage === language}
          title={languageNames[language]}
          onClick={() => selectLanguage(language)}
        >
          {language.toUpperCase()}
        </Button>
      ))}
    </div>
  );
};

export default LanguageSwitch;
