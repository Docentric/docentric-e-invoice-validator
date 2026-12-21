import { readFile } from "node:fs/promises";
import type { Locator, Page } from "@playwright/test";
import { resolveTestFile } from "./testFiles";

/** The operations of the web UI. The values are the same as `OperationType` in `Index.tsx`. */
export const operations = {
  "Validate PDF": "validate-pdf",
  "Validate XML": "validate-xml",
  "Extract XML from PDF": "extract",
  "Convert XML to PDF": "convert-xml-to-pdf",
} as const;

/** The English label of an operation. */
export type OperationLabel = keyof typeof operations;

/** The start page of the web UI. */
export class IndexPage {
  readonly dropZone: Locator;
  readonly fileInput: Locator;
  readonly selectedFileName: Locator;
  readonly runButton: Locator;
  readonly toast: Locator;
  readonly resultCard: Locator;
  readonly resultStatus: Locator;
  readonly resultContent: Locator;
  readonly resultContentText: Locator;
  readonly downloadButton: Locator;
  readonly diagnostics: Locator;

  /** @param page - The browser page. */
  constructor(readonly page: Page) {
    this.dropZone = page.getByTestId("drop-zone");
    this.fileInput = page.getByTestId("file-input");
    this.selectedFileName = page.getByTestId("selected-file-name");
    this.runButton = page.getByTestId("run-operation");
    this.toast = page.getByTestId("toast");
    this.resultCard = page.getByTestId("result-card");
    this.resultStatus = page.getByTestId("result-status");
    this.resultContent = page.getByTestId("result-content");
    this.resultContentText = page.getByTestId("result-content-text");
    this.downloadButton = page.getByTestId("download-result");
    this.diagnostics = page.getByTestId("result-diagnostics");
  }

  /**
   * Finds the button that selects an operation.
   * @param operation - The English label of the operation.
   * @returns The button.
   */
  operationButton(operation: OperationLabel): Locator {
    return this.page.getByTestId(`operation-${operations[operation]}`);
  }

  /**
   * Finds the status line of a server component.
   * @param component - The component.
   * @returns The status line.
   */
  health(component: "java" | "mustang"): Locator {
    return this.page.getByTestId(`health-${component}`);
  }

  /**
   * Finds a part of the PDF validation result.
   * @param part - The part of the result.
   * @returns The element, which has the result in `data-valid`.
   */
  pdfCheck(part: "xml" | "pdfa" | "signature"): Locator {
    return this.page.getByTestId(`pdf-check-${part}`);
  }

  /**
   * Selects a file with the file input.
   * @param file - The file, see {@link resolveTestFile}.
   */
  async selectFile(file: string): Promise<void> {
    await this.fileInput.setInputFiles(resolveTestFile(file));
  }

  /**
   * Drops a file on the upload area.
   * @param file - The file, see {@link resolveTestFile}.
   */
  async dropFile(file: string): Promise<void> {
    const filePath = resolveTestFile(file);
    const dataTransfer = await this.page.evaluateHandle(
      ({ content, name }) => {
        const transfer = new DataTransfer();
        transfer.items.add(new File([Uint8Array.from(atob(content), (char) => char.charCodeAt(0))], name));
        return transfer;
      },
      { content: (await readFile(filePath)).toString("base64"), name: filePath.split(/[\\/]/).at(-1) ?? file },
    );
    await this.dropZone.dispatchEvent("drop", { dataTransfer });
  }
}
