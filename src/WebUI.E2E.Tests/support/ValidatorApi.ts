import { expect, type BrowserContext, type Request, type Response } from "@playwright/test";

/** The text fields of the API responses. Each endpoint returns only some of them. */
export interface OperationResponse {
  /** The error code, `Success` when the operation completed. */
  errorCode: string;
  /** Details from Mustang CLI about a failed operation. */
  diagnosticsErrorMessage?: string | null;
  /** The XML report of a validation. */
  validationReport?: string | null;
  /** The XML that was extracted from a PDF. */
  xml?: string | null;
  /** The generated PDF, base64 encoded. */
  pdf?: string | null;
}

/** A field of {@link OperationResponse} that the result card shows. */
export type ContentField = "validationReport" | "xml" | "pdf";

const isOperation = (url: string): boolean => /^\/api\/(pdf|xml)\//.test(new URL(url).pathname);

/** Records the operation requests that the web UI sends to the API. */
export class ValidatorApi {
  private readonly requests: Request[] = [];
  private readonly responses: Response[] = [];

  /** @param context - The browser context to record. */
  constructor(context: BrowserContext) {
    context.on("request", (request) => {
      if (isOperation(request.url())) this.requests.push(request);
    });
    context.on("response", (response) => {
      if (isOperation(response.url())) this.responses.push(response);
    });
  }

  /** The number of operation requests. */
  get requestCount(): number {
    return this.requests.length;
  }

  /** @returns The response of the only operation request in the scenario. */
  async response(): Promise<Response> {
    await expect.poll(() => this.responses.length, { message: "Number of API responses", timeout: 60_000 }).toBe(1);
    return this.responses[0];
  }

  /** @returns The JSON body of the only operation request in the scenario. */
  async body(): Promise<OperationResponse> {
    return (await (await this.response()).json()) as OperationResponse;
  }

  /**
   * Reads a content field that must have a value.
   * @param field - The field name.
   * @returns The value of the field.
   */
  async content(field: ContentField): Promise<string> {
    const value = (await this.body())[field];
    expect(value, `API response field ${field}`).toBeTruthy();
    return value ?? "";
  }
}
