import { useTranslation } from "react-i18next";

/**
 * Page for a URL that matches no route. Links to the start page.
 * @returns The page content.
 */
const NotFound = () => {
  const { t } = useTranslation();

  return (
    <div className="flex min-h-screen items-center justify-center bg-muted">
      <div className="text-center">
        <h1 className="mb-4 text-4xl font-bold">404</h1>
        <p className="mb-4 text-xl text-muted-foreground">{t("notFound.message")}</p>
        <a href="/" className="text-primary underline hover:text-primary/90">
          {t("notFound.startPageLink")}
        </a>
      </div>
    </div>
  );
};

export default NotFound;
