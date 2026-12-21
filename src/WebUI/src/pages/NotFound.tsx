import { languageQueryParameter } from "@/i18n";
import { useTranslation } from "react-i18next";
import { useSearchParams } from "react-router-dom";

/**
 * Page for a URL that matches no route. Links to the start page.
 * @returns The page content.
 */
const NotFound = () => {
  const { t } = useTranslation();
  const [searchParams] = useSearchParams();

  // The detected language is not stored, so keep a language from the URL. Otherwise the start page can use a different language.
  const language = searchParams.get(languageQueryParameter);
  const startPageUrl = language
    ? `/?${new URLSearchParams({ [languageQueryParameter]: language }).toString()}`
    : "/";

  return (
    <div className="flex min-h-screen items-center justify-center bg-muted">
      <div className="text-center">
        <h1 className="mb-4 text-4xl font-bold">404</h1>
        <p className="mb-4 text-xl text-muted-foreground">{t("notFound.message")}</p>
        <a href={startPageUrl} className="text-primary underline hover:text-primary/90">
          {t("notFound.startPageLink")}
        </a>
      </div>
    </div>
  );
};

export default NotFound;
