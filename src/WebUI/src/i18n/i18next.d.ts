import "i18next";
import type en from "../locales/en.json";

// The English locale file defines the translation keys, so the compiler rejects a key that does not exist.
declare module "i18next" {
  interface CustomTypeOptions {
    defaultNS: "translation";
    resources: {
      translation: typeof en;
    };
  }
}
