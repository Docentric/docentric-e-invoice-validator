import { Button } from "@/components/ui/button";
import { useI18n } from "@/i18n/LanguageContext";
import { languageOptions } from "@/i18n/translations";

/**
 * Buttons that switch the user interface between English and German.
 */
const LanguageSwitch = () => {
  const { language, setLanguage, t } = useI18n();

  return (
    <div className="flex items-center gap-1" role="group" aria-label={t("language.label")}>
      {languageOptions.map((option) => (
        <Button
          key={option.code}
          type="button"
          size="sm"
          variant={language === option.code ? "default" : "outline"}
          aria-pressed={language === option.code}
          onClick={() => setLanguage(option.code)}
          className="h-8 min-w-11 px-3 text-xs font-semibold"
        >
          {option.label}
        </Button>
      ))}
    </div>
  );
};

export { LanguageSwitch };
