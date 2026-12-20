import type de from "@/locales/de.json";
import type en from "@/locales/en.json";

// These types make `npm run typecheck` fail when a locale file has a key that another locale file does not have.
// The error message names the missing key.

/** All keys of a locale file as dot-separated paths, for example `toast.errorCode`. */
type LocaleKeys<T> = {
  [K in keyof T & string]: T[K] extends Record<string, unknown> ? `${K}.${LocaleKeys<T[K]>}` : K;
}[keyof T & string];

/** The keys of the source locale file that the target locale file does not have. */
type MissingKeys<Source, Target> = Exclude<LocaleKeys<Source>, LocaleKeys<Target>>;

/** Accepts only `never`, so the compiler shows an error when the list of missing keys is not empty. */
type ExpectNoKeys<T extends never> = T;

/** Fails the type check when the German locale file does not have a key of the English locale file. */
export type GermanHasAllEnglishKeys = ExpectNoKeys<MissingKeys<typeof en, typeof de>>;

/** Fails the type check when the English locale file does not have a key of the German locale file. */
export type EnglishHasAllGermanKeys = ExpectNoKeys<MissingKeys<typeof de, typeof en>>;
