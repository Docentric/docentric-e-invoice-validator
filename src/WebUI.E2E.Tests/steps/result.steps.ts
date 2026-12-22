import { readFile } from "node:fs/promises";
import { expect } from "@playwright/test";
import { createBdd, defineParameterType } from "playwright-bdd";
import { test } from "../support/fixtures";
import type { ContentField } from "../support/ValidatorApi";

const { When, Then } = createBdd(test);

defineParameterType({
  name: "contentField",
  regexp: /"(validationReport|xml|pdf)"/,
  transformer: (field: string) => field as ContentField,
});

const escapeRegExp = (text: string): string => text.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");

/**
 * Creates the pattern for a toast text.
 * @param text - The complete text. `{duration}` and `{size}` stand for a value that is different in each run or that
 * depends on the line endings of the file.
 * @returns The pattern for the complete text.
 */
const toastPattern = (text: string): RegExp =>
  new RegExp(
    `^${escapeRegExp(text)
      .replaceAll("\\{duration\\}", "\\d+([.,]\\d{2})? ?m?s")
      .replaceAll("\\{size\\}", "\\d+[.,]\\d KB")}$`,
  );

Then(
  "I see a {word} toast with the title {string} and the text {string}",
  async ({ indexPage }, variant: string, title: string, text: string) => {
    // Mustang CLI needs several seconds for some files.
    await expect(indexPage.toast.getByText(title, { exact: true })).toBeVisible({ timeout: 60_000 });
    await expect(indexPage.toast.getByText(toastPattern(text))).toBeVisible();
    await expect(indexPage.toast).toHaveAttribute("data-variant", variant);
  },
);

Then("the result status is {string}", async ({ indexPage }, status: string) => {
  await expect(indexPage.resultStatus).toHaveText(status);
});

Then("the page shows no result", async ({ indexPage }) => {
  await expect(indexPage.resultCard).toHaveCount(0);
});

Then(
  "the result section {string} shows the {contentField} from the API",
  async ({ indexPage, api }, heading: string, field: ContentField) => {
    await expect(indexPage.resultContent.getByRole("heading")).toHaveText(heading);
    expect(await indexPage.resultContentText.textContent()).toBe(await api.content(field));
  },
);

Then("the result has no content section and no download button", async ({ indexPage }) => {
  await expect(indexPage.resultCard).toBeVisible();
  await expect(indexPage.resultContent).toHaveCount(0);
  await expect(indexPage.downloadButton).toHaveCount(0);
});

Then("the diagnostics show the text from the API", async ({ indexPage, api }) => {
  const { diagnosticsErrorMessage } = await api.body();
  expect(diagnosticsErrorMessage, "API response field diagnosticsErrorMessage").toBeTruthy();
  expect(await indexPage.diagnostics.textContent()).toBe(diagnosticsErrorMessage);
});

Then("the result has no diagnostics", async ({ indexPage }) => {
  await expect(indexPage.resultCard).toBeVisible();
  await expect(indexPage.diagnostics).toHaveCount(0);
});

Then(
  "the PDF checks show XML invoice {word}, PDF\\/A-3 {word} and signature {word}",
  async ({ indexPage }, xml: string, pdfa: string, signature: string) => {
    await expect(indexPage.pdfCheck("xml")).toHaveAttribute("data-valid", String(xml === "valid"));
    await expect(indexPage.pdfCheck("pdfa")).toHaveAttribute("data-valid", String(pdfa === "valid"));
    await expect(indexPage.pdfCheck("signature")).toHaveAttribute("data-valid", String(signature === "valid"));
  },
);

Then("the PDF\\/A-3 check shows {string}", async ({ indexPage }, text: string) => {
  await expect(indexPage.pdfCheck("pdfa")).toContainText(text);
});

Then("the page shows no Java stack trace", async ({ indexPage, page }) => {
  await expect(indexPage.resultCard).toBeVisible();
  const text = await page.locator("body").textContent();
  expect(text).not.toMatch(/<stacktrace>|\bat org\.mustangproject|java\.lang\.NullPointerException/);
});

When("I click the download button {string}", async ({ indexPage, page, downloaded }, button: string) => {
  await expect(indexPage.downloadButton).toHaveText(button);
  const downloadPromise = page.waitForEvent("download");
  await indexPage.downloadButton.click();
  downloaded.file = await downloadPromise;
});

// Use this step after the check of the toast. The browser can need longer to save the file than the toast is visible.
Then(
  "the downloaded file {string} has the {contentField} from the API",
  async ({ api, downloaded }, fileName: string, field: ContentField) => {
    const { file } = downloaded;
    if (!file) throw new Error("The scenario has no step that downloads a file.");

    // The web UI adds the current time to the file name.
    expect(file.suggestedFilename()).toMatch(new RegExp(`^${escapeRegExp(fileName).replace("\\{time\\}", "\\d+")}$`));
    const content = await readFile(await file.path());
    const expected = Buffer.from(await api.content(field), field === "pdf" ? "base64" : "utf8");
    expect(content.equals(expected), "The downloaded file has the content from the API").toBe(true);
  },
);
