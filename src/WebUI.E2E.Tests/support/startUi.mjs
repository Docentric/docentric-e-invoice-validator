// Generates the tests from the feature files and opens the Playwright UI mode.
// Visual Studio can start only a JavaScript file (.vscode/launch.json), not an npm script.
import { spawnSync } from "node:child_process";
import path from "node:path";

const run = (packageFile, ...args) => {
  const file = path.join(import.meta.dirname, "../node_modules", packageFile);
  const { status } = spawnSync(process.execPath, [file, ...args], { stdio: "inherit" });
  if (status !== 0) process.exit(status ?? 1);
};

run("playwright-bdd/dist/cli/index.js");
run("@playwright/test/cli.js", "test", "--ui");
