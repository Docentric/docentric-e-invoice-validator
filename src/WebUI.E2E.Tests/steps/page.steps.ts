import { expect } from "@playwright/test";
import { createBdd, type DataTable } from "playwright-bdd";
import { test } from "../support/fixtures";

const { Given, When, Then } = createBdd(test);

Given("I open the page {string}", async ({ page }, path: string) => {
  await page.goto(path);
});

When("I reload the page", async ({ page, indexPage }) => {
  // A reload stops a health request that still runs, and Firefox then writes an error to the console.
  await expect(indexPage.health("java")).toHaveText(/\(.+\)$/);
  await page.reload();
});

When("I click the link {string}", async ({ page }, name: string) => {
  await page.getByRole("link", { name }).click();
});

When("I select the language {string}", async ({ page }, name: string) => {
  await page.getByRole("button", { name, exact: true }).click();
});

Then("I see the heading {string}", async ({ page }, name: string) => {
  await expect(page.getByRole("heading", { name, exact: true })).toBeVisible();
});

Then("I see the text {string}", async ({ page }, text: string) => {
  await expect(page.getByText(text, { exact: true })).toBeVisible();
});

Then("the page language is {string}", async ({ page }, language: string) => {
  await expect(page.locator("html")).toHaveAttribute("lang", language);
});

Then("the page has the address {string}", async ({ page }, path: string) => {
  await expect(page).toHaveURL(path);
});

Then("the server status shows Java and Mustang CLI with the versions from the health API", async ({ indexPage, request }) => {
  const health = (await (await request.get("/api/health")).json()) as { javaVersion: string; mustangCliVersion: string };
  await expect(indexPage.health("java")).toHaveText(`Java:Available (${health.javaVersion})`);
  await expect(indexPage.health("mustang")).toHaveText(`Mustang CLI:Available (v${health.mustangCliVersion})`);
});

Then("the server status shows {string} for Java and Mustang CLI", async ({ indexPage }, status: string) => {
  await expect(indexPage.health("java")).toHaveText(`Java:${status}`);
  await expect(indexPage.health("mustang")).toHaveText(`Mustang CLI:${status}`);
});

Then(
  "the link {string} opens {string} in a new tab with the text {string}",
  async ({ page }, name: string, path: string, text: string) => {
    const newTabPromise = page.waitForEvent("popup");
    await page.getByRole("link", { name }).click();
    const newTab = await newTabPromise;
    await expect(newTab).toHaveURL((url) => url.pathname.startsWith(path));
    // ReDoc also has the text in a menu that is closed.
    await expect(newTab.getByText(text).filter({ visible: true }).first()).toBeVisible();
  },
);

Then("the page has only these links:", async ({ page }, table: DataTable) => {
  const readAddresses = () => page.getByRole("link").evaluateAll((links) => links.map((link) => link.getAttribute("href")).toSorted());
  await expect.poll(readAddresses).toEqual(table.hashes().map((row) => row.address).toSorted());
});

Then("the link {string} opens the website {string} in a new tab", async ({ page, context }, name: string, address: string) => {
  // The scenario checks the web UI, so it must not depend on the website.
  await context.route(address, (route) => route.fulfill({ contentType: "text/html", body: "<!DOCTYPE html><title>Website</title>" }));
  const newTabPromise = page.waitForEvent("popup");
  await page.getByRole("link", { name }).click();
  const newTab = await newTabPromise;
  await expect(newTab).toHaveURL(address);
  await expect(newTab).toHaveTitle("Website");
});

Then("the website {string} exists", async ({ request }, address: string) => {
  // Try again after a short time, because a website can be busy.
  await expect(async () => {
    expect((await request.get(address, { timeout: 15_000 })).status()).toBe(200);
  }).toPass({ timeout: 60_000, intervals: [2_000, 5_000, 10_000] });
});
