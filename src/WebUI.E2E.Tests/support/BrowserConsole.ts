import { setTimeout } from "node:timers/promises";
import { expect, type BrowserContext } from "@playwright/test";

/**
 * Records the console output and the uncaught errors of all pages in a browser context, and compares them with the
 * output that the scenario expects. Without an expected message, any output is a failure.
 * Messages from the internal pages of Edge are not recorded, because they do not come from the web UI.
 */
export class BrowserConsole {
  private readonly messages: string[] = [];
  private readonly expected: RegExp[] = [];

  /**
   * @param context - The browser context to record.
   * @param browserName - The browser engine. Firefox does not write failed requests to the console.
   */
  constructor(
    context: BrowserContext,
    private readonly browserName: string,
  ) {
    context.on("console", (message) => {
      // After a download, Edge on Linux opens its own page edge://downloads-hub, which fails to load a file icon.
      if (message.location().url.startsWith("edge://")) return;
      this.messages.push(`${message.type()}: ${message.text()}`);
    });
    context.on("weberror", (error) => this.messages.push(`uncaught: ${error.error().message}`));
  }

  /**
   * Expects one more console message.
   * @param pattern - The pattern of the message, which starts with the message type, for example `error: `.
   */
  expectMessage(pattern: RegExp): void {
    this.expected.push(pattern);
  }

  /**
   * Expects the message that Chrome and Edge write for a response with an error status.
   * @param status - The HTTP status code.
   */
  expectFailedResponse(status: number): void {
    if (this.browserName !== "firefox") {
      this.expectMessage(new RegExp(`^error: Failed to load resource: the server responded with a status of ${status} `));
    }
  }

  /** Expects the message that Chrome and Edge write for a request that gets no response. */
  expectFailedConnection(): void {
    if (this.browserName !== "firefox") {
      this.expectMessage(/^error: Failed to load resource: net::ERR_FAILED/);
    }
  }

  /** Checks that the recorded output has each expected message one time and nothing else. */
  async verify(): Promise<void> {
    await expect.poll(() => this.compare(), "Expected browser console output").toMatchObject({ missing: [] });
    // The browser can write a message a short time after the page shows the result, so wait before the last check.
    await setTimeout(500);
    expect(this.compare(), "Browser console output").toEqual({ unexpected: [], missing: [] });
  }

  private compare(): { unexpected: string[]; missing: string[] } {
    const unexpected = [...this.messages];
    const missing = this.expected.filter((pattern) => {
      const index = unexpected.findIndex((message) => pattern.test(message));
      if (index >= 0) unexpected.splice(index, 1);
      return index < 0;
    });
    return { unexpected, missing: missing.map(String) };
  }
}
