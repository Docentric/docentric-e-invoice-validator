import type { GitHubActionOptions } from "@estruyf/github-actions-reporter";
import { defineConfig, devices, type ReporterDescription } from "@playwright/test";
import { cucumberReporter, defineBddConfig } from "playwright-bdd";

const isCI = !!process.env.CI;
// webui-e2e-tests.ps1 -RecordAll sets this variable.
const recordAll = process.env.E2E_RECORD_ALL === "1";
const port = process.env.E2E_PORT ?? "18123";
const baseURL = `http://localhost:${port}`;

const testDir = defineBddConfig({
  features: "features/*.feature",
  steps: ["steps/*.ts", "support/fixtures.ts"],
});

// In CI the workflow builds the server in a separate step, so that a build error is not reported as a test timeout.
const buildOption = isCI ? "--no-build" : "";

const summaryOptions: Partial<GitHubActionOptions> = {
  title: "WebUI E2E Tests",
  useDetails: true,
  showError: true,
  errorFormat: "short",
  showFailedOverview: true,
};

// The first reporter adds an annotation for each failed test, the second adds the result table to the job summary.
const ciReporters: ReporterDescription[] = [["github"], ["@estruyf/github-actions-reporter", summaryOptions]];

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
    ...(isCI ? ciReporters : [["list"] as const]),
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
    trace: recordAll ? "on" : "retain-on-failure",
    screenshot: recordAll ? "on" : "only-on-failure",
    video: recordAll ? "on" : "retain-on-failure",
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
