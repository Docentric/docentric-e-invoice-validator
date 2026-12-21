import { expect } from "@playwright/test";
import { createBdd, defineParameterType } from "playwright-bdd";
import { test } from "../support/fixtures";
import { operations, type OperationLabel } from "../support/IndexPage";

const { Given, When, Then } = createBdd(test);

defineParameterType({
  name: "operation",
  regexp: new RegExp(`"(${Object.keys(operations).join("|")})"`),
  transformer: (label: string) => label as OperationLabel,
});

Given("I am on the start page", async ({ page }) => {
  await page.goto("/");
});

Given("I select the operation {operation}", async ({ indexPage }, operation: OperationLabel) => {
  await indexPage.operationButton(operation).click();
});

When("I select the file {string}", async ({ indexPage }, file: string) => {
  await indexPage.selectFile(file);
});

When("I drop the file {string} on the upload area", async ({ indexPage }, file: string) => {
  await indexPage.dropFile(file);
});

When("I run the operation", async ({ indexPage }) => {
  await indexPage.runButton.click();
});

When("I upload {string} and run the operation", async ({ indexPage }, file: string) => {
  await indexPage.selectFile(file);
  await indexPage.runButton.click();
});

Then("the selected file name is {string}", async ({ indexPage }, name: string) => {
  await expect(indexPage.selectedFileName).toHaveText(name);
});

Then("the run button is disabled", async ({ indexPage }) => {
  await expect(indexPage.runButton).toBeDisabled();
});

Then("the run button is enabled", async ({ indexPage }) => {
  await expect(indexPage.runButton).toBeEnabled();
});

Then("the run button shows {string}", async ({ indexPage }, text: string) => {
  await expect(indexPage.runButton).toHaveText(text);
});
