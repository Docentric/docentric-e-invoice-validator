import { defineConfig, devices } from "@playwright/test";
import { cucumberReporter, defineBddConfig } from "playwright-bdd";

const isCI = !!process.env.CI;
const port = process.env.E2E_PORT ?? "18123";
const baseURL = `http://localhost:${port}`;

const testDir = defineBddConfig({
  features: "features/*.feature",
  steps: ["steps/*.ts", "support/fixtures.ts"],
});

// In CI the workflow builds the server in a separate step, so that a build error is not reported as a test timeout.
const buildOption = isCI ? "--no-build" : "";

export default defineConfig({
  testDir,
  // The validation of a PDF starts a Java process, which can take several seconds on a busy computer.
  timeout: 90_000,
  expect: { timeout: 10_000 },
  fullyParallel: true,
  forbidOnly: isCI,
  retries: isCI ? 1 : 0,
  // Each API call starts a Java process with a heap of up to 1 GB, so limit the number of parallel tests.
  workers: isCI ? 2 : 4,
  reporter: [
    isCI ? ["github"] : ["list"],
    ["html", { open: "never" }],
    // The Playwright report has the traces and videos. Without them the Cucumber report stays small.
    cucumberReporter("html", {
      outputFile: "cucumber-report/index.html",
      skipAttachments: ["application/zip", "video/webm"],
    }),
  ],
  use: {
    baseURL,
    // The web UI selects its language from the browser language.
    locale: "en-US",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
    video: "retain-on-failure",
  },
  // The @external scenarios send requests without a browser, so one project is sufficient.
  projects: [
    { name: "chrome", use: { ...devices["Desktop Chrome"], channel: "chrome" } },
    { name: "edge", use: { ...devices["Desktop Edge"], channel: "msedge" }, grepInvert: /@external/ },
    { name: "firefox", use: { ...devices["Desktop Firefox"] }, grepInvert: /@external/ },
  ],
  webServer: {
    command: `dotnet run --project ../Server/RestServer.csproj --configuration Release ${buildOption} --no-launch-profile -- --Kestrel:Endpoints:Http:Url=${baseURL}`,
    url: `${baseURL}/api/health`,
    reuseExistingServer: !isCI,
    // The first local start builds the server and the web UI.
    timeout: 300_000,
  },
});
