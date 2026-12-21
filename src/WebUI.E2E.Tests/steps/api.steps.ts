import { expect } from "@playwright/test";
import { createBdd } from "playwright-bdd";
import { test } from "../support/fixtures";

const { Given, Then } = createBdd(test);

const networkErrorTexts: Record<string, string> = {
  chromium: "Failed to fetch",
  firefox: "NetworkError when attempting to fetch resource.",
};

Then("the API returns the status {int}", async ({ api, browserConsole }, status: number) => {
  expect((await api.response()).status()).toBe(status);
  if (status >= 400) browserConsole.expectFailedResponse(status);
});

Then("no request goes to the API", async ({ api }) => {
  expect(api.requestCount).toBe(0);
});

Given("the API {string} returns the status {int} with an HTML page", async ({ page }, path: string, status: number) => {
  await page.route(`**${path}`, (route) =>
    route.fulfill({ status, contentType: "text/html", body: "<html><body>Bad gateway</body></html>" }),
  );
});

Given("the API {string} returns incomplete JSON", async ({ page }, path: string) => {
  await page.route(`**${path}`, (route) => route.fulfill({ status: 200, contentType: "application/json", body: '{"success":' }));
});

Given(
  "the API {string} returns the status {int} with the error code {string} and no message",
  async ({ page }, path: string, status: number, errorCode: string) => {
    await page.route(`**${path}`, (route) =>
      route.fulfill({
        status,
        json: { success: false, errorCode, errorMessage: null, diagnosticsErrorMessage: null, isValid: false, validationReport: null },
      }),
    );
  },
);

Given("the API {string} cannot be reached", async ({ page, browserConsole }, path: string) => {
  await page.route(`**${path}`, (route) => route.abort());
  browserConsole.expectFailedConnection();
});

Given("the API {string} answers after {int} seconds", async ({ page }, path: string, seconds: number) => {
  await page.route(`**${path}`, async (route) => {
    await new Promise((resolve) => setTimeout(resolve, seconds * 1000));
    await route.continue();
  });
});

Given("the health API returns that Java and Mustang CLI are not present", async ({ page }) => {
  await page.route("**/api/health", (route) =>
    route.fulfill({
      json: { healthy: false, javaPresent: false, javaVersion: null, mustangCliPresent: false, mustangCliVersion: null },
    }),
  );
});

Then("I see a toast with the title {string} and the network error of the browser", async ({ indexPage, browserName }, title: string) => {
  await expect(indexPage.toast.getByText(title, { exact: true })).toBeVisible();
  await expect(indexPage.toast).toContainText(networkErrorTexts[browserName]);
  await expect(indexPage.toast).toHaveAttribute("data-variant", "destructive");
});

Then("the web UI writes the health error to the browser console", ({ browserConsole }) => {
  browserConsole.expectMessage(/^error: Failed to fetch health data:/);
});
