import type { Download } from "@playwright/test";
import { test as base } from "playwright-bdd";
import { BrowserConsole } from "./BrowserConsole";
import { IndexPage } from "./IndexPage";
import { ValidatorApi } from "./ValidatorApi";

/** Fixtures that the step definitions use. */
interface Fixtures {
  /** The console output of the scenario. The check at the end of the scenario runs in each scenario. */
  browserConsole: BrowserConsole;
  /** The API calls of the web UI. */
  api: ValidatorApi;
  /** The start page. */
  indexPage: IndexPage;
  /** The file that the scenario downloads. A step sets it for the steps that follow. */
  downloaded: { file?: Download };
}

/** The test object for all step definitions. */
export const test = base.extend<Fixtures>({
  browserConsole: [
    async ({ context, browserName }, use) => {
      const browserConsole = new BrowserConsole(context, browserName);
      await use(browserConsole);
      await browserConsole.verify();
    },
    { auto: true },
  ],
  api: [
    async ({ context }, use) => {
      await use(new ValidatorApi(context));
    },
    { auto: true },
  ],
  indexPage: async ({ page }, use) => {
    await use(new IndexPage(page));
  },
  // Playwright requires the destructuring pattern, also when a fixture uses no other fixture.
  downloaded: async ({}, use) => {
    await use({});
  },
});
