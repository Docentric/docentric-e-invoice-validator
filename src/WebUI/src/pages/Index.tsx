import LanguageSwitch from "@/components/LanguageSwitch";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useToast } from "@/hooks/use-toast";
import i18n from "@/i18n";
import { AlertCircle, CheckCircle, Download, FileText, MinusCircle, Upload, XCircle } from "lucide-react";
import { useEffect, useState } from "react";
import { Trans, useTranslation } from "react-i18next";

/** Health check result interface */
interface ServerHealthResult {
  /** Indicates if the server is healthy */
  healthy: boolean;
  /** Is Java present on the server */
  javaPresent: boolean;
  /** The version of Java installed on the server */
  javaVersion: string | null;
  /** Is Mustang CLI present on the server */
  mustangCliPresent: boolean;
  /** The version of Mustang CLI installed on the server */
  mustangCliVersion: string | null;
}

/** Base interface for operation results */
interface BaseFileOperationResult {
  /** Indicates if the operation was successful */
  success: boolean;
  /** Error code */
  errorCode: string;
  /** Error message */
  errorMessage: string | null;
  /** Diagnostics error message containing details about the error */
  diagnosticsErrorMessage: string | null;
}

/* General file validation result interface */
interface FileValidationResult extends BaseFileOperationResult {
  /* Indicates if the file is valid */
  isValid: boolean;
  /* XML validation report as string */
  validationReport: string;
}

/* PDF file validation result interface */
interface PdfFileValidationResult extends BaseFileOperationResult {
  /* Indicates if the file is valid */
  isValid: boolean;
  /* Indicates if the PDF signature is valid */
  isSignatureValid: boolean;
  /* Indicates if the PDF/A part is valid */
  isPdfValid: boolean;
  /* Indicates if the embedded XML invoice data is valid */
  isXmlValid: boolean;
  /* XML validation report as string */
  validationReport: string;
}

/* XML file validation result interface */
interface ExtractXmlFromPdfResult extends BaseFileOperationResult {
  /* Extracted XML content as string */
  xml: string | null;
}

/* Convert XML to PDF result interface */
interface ConvertXmlToPdfResult extends BaseFileOperationResult {
  /* Generated PDF content as base64 string */
  pdf: string | null;
}

type OperationType = "validate-pdf" | "validate-xml" | "extract" | "convert-xml-to-pdf";

/**
 * Creates the error for an API response that the page cannot use.
 * @param status - The HTTP status code of the response.
 * @param messageKey - The translation key of the error text.
 * @returns The error with the text that the page shows to the user, in the current language.
 */
const createResponseError = (
  status: number,
  messageKey: "errors.responseWithoutDetails" | "errors.responseUnreadable",
): Error => new Error(i18n.t(messageKey, { status }));

/**
 * Reads the JSON body of an API response.
 * @param response - The fetch response.
 * @returns The parsed response body.
 * @throws Error when the response has no JSON body (for example an HTML error page from a proxy), when the JSON
 * body is empty or not valid, or when the body is not a JSON object.
 */
const readJsonResponse = async <T,>(response: Response): Promise<T> => {
  const contentType = response.headers.get("content-type") ?? "";
  if (!contentType.toLowerCase().includes("application/json")) {
    throw createResponseError(response.status, "errors.responseWithoutDetails");
  }

  let body: unknown;
  try {
    body = await response.json();
  } catch (error) {
    // An empty or truncated body is not valid JSON. Other errors, for example a network error, keep their own text.
    if (error instanceof SyntaxError) {
      throw createResponseError(response.status, "errors.responseUnreadable");
    }
    throw error;
  }

  // The API always returns a JSON object. Other values, for example null, do not have the result fields.
  if (typeof body !== "object" || body === null || Array.isArray(body)) {
    throw createResponseError(response.status, "errors.responseUnreadable");
  }

  return body as T;
};

/**
 * Checks if an operation result is positive. A validation result is positive only when the file is valid.
 * @param result - The operation result.
 * @returns True when the request succeeded and the validated file (if any) is valid.
 */
const isResultPositive = (result: BaseFileOperationResult): boolean =>
  result.success && (result as Partial<FileValidationResult>).isValid !== false;

// Mapping: operation → result type
type OperationResultMap = {
  "validate-pdf": PdfFileValidationResult;
  "validate-xml": FileValidationResult;
  "extract": ExtractXmlFromPdfResult;
  "convert-xml-to-pdf": ConvertXmlToPdfResult;
};

/**
 * Start page. Shows the server status and lets the user validate a PDF or XML e-invoice, extract the XML from a PDF,
 * or convert an XML e-invoice to PDF.
 * @returns The page content.
 */
const Index = () => {
  const [file, setFile] = useState<File | null>(null);
  const [isDragging, setIsDragging] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [operation, setOperation] = useState<OperationType>("validate-pdf");
  const [result, setResult] = useState<BaseFileOperationResult | null>(null);
  const [healthData, setHealthData] = useState<ServerHealthResult | null>(null);
  const [isLoadingHealth, setIsLoadingHealth] = useState(true);
  const { toast } = useToast();
  const { t } = useTranslation();

  // Grouping separators are not used, so English numbers stay the same as before the translation.
  const formatNumber = (value: number, fractionDigits: number): string =>
    new Intl.NumberFormat(i18n.resolvedLanguage, {
      minimumFractionDigits: fractionDigits,
      maximumFractionDigits: fractionDigits,
      useGrouping: false,
    }).format(value);

  const formatFileSize = (bytes: number): string => formatNumber(bytes / 1024, 1);

  const formatDuration = (milliseconds: number): string =>
    milliseconds < 1000
      ? t("toast.durationMilliseconds", { value: formatNumber(milliseconds, 0) })
      : t("toast.durationSeconds", { value: formatNumber(milliseconds / 1000, 2) });

  const getUrlInfo = () => {
    const url = new URL(window.location.href);

    return {
      currentUrl: url.href,
      siteUrl: url.origin,
      virtualPath: url.pathname,
      queryParams: Object.fromEntries(url.searchParams.entries())
    };
  };

  const getApiEndPoint = (operation: OperationType | "health"): string => {
    const apiEndpoints: Record<OperationType | "health", string> = {
      "validate-pdf": "api/pdf/validate-zugferd",
      "validate-xml": "api/xml/validate",
      "extract": "api/pdf/extract-zugferd-xml",
      "convert-xml-to-pdf": "api/xml/convert-to-pdf",
      "health": "api/health"
    };

    return apiEndpoints[operation];
  };


  // Fetch health check data on component mount
  useEffect(() => {
    const fetchHealthData = async () => {
      try {
        setIsLoadingHealth(true);
        const response = await fetch(`${getUrlInfo().siteUrl}/${getApiEndPoint("health")}`);
        if (response.ok) {
          const data = await readJsonResponse<ServerHealthResult>(response);
          setHealthData(data);
        }
      } catch (error) {
        console.error("Failed to fetch health data:", error);
      } finally {
        setIsLoadingHealth(false);
      }
    };

    fetchHealthData();
  }, []);

  const handleDragOver = (e: React.DragEvent) => {
    e.preventDefault();
    setIsDragging(true);
  };

  const handleDragLeave = () => {
    setIsDragging(false);
  };

  const handleDownloadPDF = () => {
    const pdfContentBase64 = (result as ConvertXmlToPdfResult)?.pdf;

    if (!pdfContentBase64) return;

    const byteCharacters = atob(pdfContentBase64);
    const byteNumbers = new Array(byteCharacters.length);
    for (let i = 0; i < byteCharacters.length; i++) {
      byteNumbers[i] = byteCharacters.charCodeAt(i);
    }
    const byteArray = new Uint8Array(byteNumbers);
    const blob = new Blob([byteArray], { type: 'application/pdf' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `converted-e-invoice-${Date.now()}.pdf`;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);
    toast({
      title: t("toast.downloadedTitle"),
      description: t("toast.pdfDownloaded"),
      variant: "success"
    });
  };

  const handleDownloadXML = () => {
    const xmlContent = (result as FileValidationResult | PdfFileValidationResult)?.validationReport || (result as ExtractXmlFromPdfResult)?.xml;

    if (!xmlContent) return;

    let filename: string = `Validation-Report-${Date.now()}.xml`;
    if ((result as ExtractXmlFromPdfResult)?.xml) {
      filename = `Extracted-e-Invoice-attachment-${Date.now()}.xml`;
    }

    const blob = new Blob([xmlContent], { type: 'application/xml' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);

    toast({
      title: t("toast.downloadedTitle"),
      description: t("toast.xmlDownloaded"),
      variant: "success"
    });
  };

  const handleDrop = (e: React.DragEvent) => {
    e.preventDefault();
    setIsDragging(false);
    const droppedFile = e.dataTransfer.files[0];
    if (droppedFile) {
      setFile(droppedFile);
    }
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (e.target.files && e.target.files[0]) {
      setFile(e.target.files[0]);
    }
  };

  const handleOperation = async () => {
    if (!file) {
      toast({
        title: t("toast.noFileTitle"),
        description: t("toast.noFileDescription"),
        variant: "destructive",
      });
      return;
    }

    // Validate file type based on operation
    const isXML = file.name.toLowerCase().endsWith('.xml');
    const isPDF = file.name.toLowerCase().endsWith('.pdf');

    if ((operation === "validate-xml" || operation === "convert-xml-to-pdf") && !isXML) {
      toast({
        title: t("toast.invalidFileTypeTitle"),
        description: t("toast.xmlFileRequired"),
        variant: "destructive",
      });
      return;
    }

    if ((operation === "validate-pdf" || operation === "extract") && !isPDF) {
      toast({
        title: t("toast.invalidFileTypeTitle"),
        description: t("toast.pdfFileRequired"),
        variant: "destructive",
      });
      return;
    }

    setIsLoading(true);
    setResult(null);
    const startTime = performance.now();

    try {
      const formData = new FormData();
      formData.append("file", file);

      const response = await fetch(`${getUrlInfo().siteUrl}/${getApiEndPoint(operation)}`, {
        method: "POST",
        body: formData,
      });

      const data = await readJsonResponse<OperationResultMap[typeof operation]>(response);
      setResult(data);
      const duration = Math.round(performance.now() - startTime);

      const toastTitle: string = t(`operations.${operation}.resultTitle`);
      type toastVariantType = "default" | "success" | "info" | "warning" | "destructive";
      let toastVariant: toastVariantType = data.success ? "success" : "destructive";

      if (operation === "validate-pdf" || operation === "validate-xml") {
        const validationResult = data as PdfFileValidationResult | FileValidationResult;
        if (validationResult?.isValid === false) {
          toastVariant = "destructive";
        } else if (operation === "validate-pdf") {
          const pdfResult = data as PdfFileValidationResult;
          if (!pdfResult.isPdfValid) {
            toastVariant = "warning";
          }
        }
      }

      const getDescription = () => {
        const values = {
          fileName: file.name,
          fileSize: formatFileSize(file.size),
          duration: formatDuration(duration),
          error: data.errorMessage || t("toast.errorCode", { errorCode: data.errorCode }),
        };

        switch (operation) {
          case "extract":
            return data.errorCode === "Success"
              ? t("toast.extractSucceeded", values)
              : t("toast.extractFailed", values);
          case "convert-xml-to-pdf":
            return data.errorCode === "Success"
              ? t("toast.convertSucceeded", values)
              : t("toast.convertFailed", values);
          case "validate-pdf": {
            const pdfResult = data as PdfFileValidationResult;
            if (!pdfResult.success)
              return t("toast.validationFailed", values);
            if (!pdfResult.isValid)
              return t("toast.fileInvalid", values);
            if (!pdfResult.isPdfValid)
              return t("toast.fileValidWithPdfWarnings", values);
            return t("toast.fileValid", values);
          }
          case "validate-xml": {
            const xmlResult = data as FileValidationResult;
            if (!xmlResult.success)
              return t("toast.validationFailed", values);
            return xmlResult.isValid
              ? t("toast.fileValid", values)
              : t("toast.fileInvalid", values);
          }
        }
      };

      toast({
        title: toastTitle,
        description: getDescription(),
        variant: toastVariant,
      });
    } catch (error) {
      const duration = Math.round(performance.now() - startTime);

      toast({
        title: t("toast.operationFailedTitle"),
        description: t("toast.operationFailedDescription", {
          error: error instanceof Error ? error.message : t("toast.operationFailed"),
          duration: formatDuration(duration),
        }),
        variant: "destructive",
      });
    } finally {
      setIsLoading(false);
    }
  };

  const getResultFile = (source: BaseFileOperationResult) => {
    let result = (source as FileValidationResult | PdfFileValidationResult)?.validationReport ||
      (source as ExtractXmlFromPdfResult)?.xml;

    if (!result) {
      result = (source as ConvertXmlToPdfResult)?.pdf;
    }

    return result;
  }

  return (
    <div className="min-h-screen bg-linear-to-b from-background to-secondary">
      {/* Header */}
      <header className="border-b border-border bg-card/50 backdrop-blur-xs">
        <div className="container mx-auto px-4 py-6">
          <div className="flex items-start justify-between gap-4">
            <h1 className="text-3xl font-bold bg-linear-to-r from-primary to-accent bg-clip-text text-transparent">
              Docentric e-Invoice Document Validator
            </h1>
            <LanguageSwitch />
          </div>
          <p className="mt-2 text-muted-foreground">
            <Trans
              i18nKey="header.description"
              components={{
                // "link" is a void HTML element, so the Trans parser would not put the link text inside it.
                weblink: <a href="https://www.mustangproject.org/commandline/" target="_blank" rel="noopener noreferrer" />,
              }}
            />
          </p>
          <div className="mt-4 grid grid-cols-1 md:grid-cols-2 gap-3 text-sm">
            <div data-testid="health-java" className="flex items-center gap-2">
              {isLoadingHealth ? (
                <>
                  <AlertCircle className="h-4 w-4 text-muted-foreground animate-pulse" />
                  <span className="font-semibold">Java:</span>
                  <span className="text-muted-foreground">{t("health.checking")}</span>
                </>
              ) : healthData?.javaPresent ? (
                <>
                  <CheckCircle className="h-4 w-4 text-success" />
                  <span className="font-semibold">Java:</span>
                  <span className="text-muted-foreground">{t("health.available", { version: healthData.javaVersion ?? "" })}</span>
                </>
              ) : (
                <>
                  <XCircle className="h-4 w-4 text-destructive" />
                  <span className="font-semibold">Java:</span>
                  <span className="text-muted-foreground">{t("health.notAvailable")}</span>
                </>
              )}
            </div>
            <div data-testid="health-mustang" className="flex items-center gap-2">
              {isLoadingHealth ? (
                <>
                  <AlertCircle className="h-4 w-4 text-muted-foreground animate-pulse" />
                  <span className="font-semibold">Mustang CLI:</span>
                  <span className="text-muted-foreground">{t("health.checking")}</span>
                </>
              ) : healthData?.mustangCliPresent ? (
                <>
                  <CheckCircle className="h-4 w-4 text-success" />
                  <span className="font-semibold">Mustang CLI:</span>
                  <span className="text-muted-foreground">
                    {t("health.available", { version: `v${healthData.mustangCliVersion ?? ""}` })}
                  </span>
                </>
              ) : (
                <>
                  <XCircle className="h-4 w-4 text-destructive" />
                  <span className="font-semibold">Mustang CLI:</span>
                  <span className="text-muted-foreground">{t("health.notAvailable")}</span>
                </>
              )}
            </div>
          </div>
        </div>
      </header>

      <main className="container mx-auto px-4 py-8">
        {/* Interactive Tester Section */}
        <section className="mb-12">
          <Card className="overflow-hidden border-2 border-primary/20 shadow-lg">
            <div className="bg-linear-to-r from-primary to-accent p-6">
              <div className="flex items-start justify-between">
                <div>
                  <h2 className="text-2xl font-bold text-primary-foreground">{t("tester.title")}</h2>
                  <p className="mt-1 text-primary-foreground/90">
                    {t("tester.subtitle")}
                  </p>
                </div>
              </div>
            </div>

            <div className="p-6 space-y-6">
              {/* File Upload Area */}
              <div
                data-testid="drop-zone"
                onDragOver={handleDragOver}
                onDragLeave={handleDragLeave}
                onDrop={handleDrop}
                className={`relative border-2 border-dashed rounded-lg p-8 text-center transition-all ${isDragging
                  ? "border-primary bg-primary/5 scale-105"
                  : "border-border hover:border-primary/50"
                  }`}
              >
                <input
                  type="file"
                  id="file-upload"
                  data-testid="file-input"
                  className="hidden"
                  accept=".pdf,.xml"
                  onChange={handleFileChange}
                />
                <label htmlFor="file-upload" className="cursor-pointer">
                  <Upload className="mx-auto h-12 w-12 text-muted-foreground mb-4" />
                  <p data-testid="selected-file-name" className="text-lg font-medium text-foreground mb-2">
                    {file ? file.name : t("upload.dropHere")}
                  </p>
                  <p className="text-sm text-muted-foreground">
                    {t("upload.supportedFiles")}
                  </p>
                </label>
              </div>

              {/* Operation Selection */}
              <div className="space-y-3">
                <label className="text-sm font-semibold text-foreground">{t("operations.selectLabel")}</label>
                <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
                  <Button
                    data-testid="operation-validate-pdf"
                    variant={operation === "validate-pdf" ? "default" : "outline"}
                    onClick={() => {
                      setResult(null);
                      setOperation("validate-pdf");
                    }}
                    className="h-auto py-4 flex flex-col items-start gap-2"
                  >
                    <span className="font-semibold">{t("operations.validate-pdf.label")}</span>
                    <span className="text-xs opacity-80">{t("operations.validate-pdf.hint")}</span>
                  </Button>
                  <Button
                    data-testid="operation-validate-xml"
                    variant={operation === "validate-xml" ? "default" : "outline"}
                    onClick={() => {
                      setResult(null);
                      setOperation("validate-xml");
                    }}
                    className="h-auto py-4 flex flex-col items-start gap-2"
                  >
                    <span className="font-semibold">{t("operations.validate-xml.label")}</span>
                    <span className="text-xs opacity-80">{t("operations.validate-xml.hint")}</span>
                  </Button>
                  <Button
                    data-testid="operation-extract"
                    variant={operation === "extract" ? "default" : "outline"}
                    onClick={() => {
                      setResult(null);
                      setOperation("extract");
                    }}
                    className="h-auto py-4 flex flex-col items-start gap-2"
                  >
                    <span className="font-semibold">{t("operations.extract.label")}</span>
                    <span className="text-xs opacity-80">{t("operations.extract.hint")}</span>
                  </Button>
                  <Button
                    data-testid="operation-convert-xml-to-pdf"
                    variant={operation === "convert-xml-to-pdf" ? "default" : "outline"}
                    onClick={() => {
                      setResult(null);
                      setOperation("convert-xml-to-pdf");
                    }}
                    className="h-auto py-4 flex flex-col items-start gap-2"
                  >
                    <span className="font-semibold">{t("operations.convert-xml-to-pdf.label")}</span>
                    <span className="text-xs opacity-80">{t("operations.convert-xml-to-pdf.hint")}</span>
                  </Button>
                </div>
              </div>

              <Button
                data-testid="run-operation"
                onClick={handleOperation}
                disabled={!file || isLoading}
                className="w-full bg-linear-to-r from-primary to-accent hover:opacity-90 transition-opacity"
                size="lg"
              >
                {isLoading ? t("operations.processing") : t(`operations.${operation}.label`)}
              </Button>

              {/* Results */}
              {result && (
                <Card data-testid="result-card" className="border-2 p-6 space-y-4">
                  <div className="flex items-center gap-3">
                    {isResultPositive(result) ? (
                      <CheckCircle className="h-8 w-8 text-success" />
                    ) : (
                      /*<XCircle className="h-8 w-8 text-destructive" />*/
                      <AlertCircle className="h-8 w-8 text-muted-foreground" />
                    )}
                    <div>
                      <h3 data-testid="result-status" className="text-xl font-bold capitalize">{isResultPositive(result) ? t("result.valid") : t("result.invalid")}</h3>
                      {!result.success && result.errorMessage && (
                        <p className="text-sm text-muted-foreground">{result.errorMessage}</p>
                      )}
                    </div>
                  </div>

                  {/* PDF sub-validation breakdown */}
                  {operation === "validate-pdf" && (() => {
                    const pdfResult = result as PdfFileValidationResult;
                    return (
                      <div className="flex flex-wrap gap-3 text-sm">
                        <div data-testid="pdf-check-xml" data-valid={pdfResult.isXmlValid} className="flex items-center gap-1.5">
                          {pdfResult.isXmlValid
                            ? <CheckCircle className="h-4 w-4 text-success" />
                            : <XCircle className="h-4 w-4 text-destructive" />}
                          <span>{t("result.xmlInvoice")}</span>
                        </div>
                        <div data-testid="pdf-check-pdfa" data-valid={pdfResult.isPdfValid} className="flex items-center gap-1.5">
                          {pdfResult.isPdfValid
                            ? <CheckCircle className="h-4 w-4 text-success" />
                            : <AlertCircle className="h-4 w-4 text-warning" />}
                          <span>PDF/A-3</span>
                          {!pdfResult.isPdfValid && pdfResult.isValid && (
                            <span className="text-xs text-muted-foreground">{t("result.pdfWarningOnly")}</span>
                          )}
                        </div>
                        <div data-testid="pdf-check-signature" data-valid={pdfResult.isSignatureValid} className="flex items-center gap-1.5">
                          {pdfResult.isSignatureValid
                            ? <CheckCircle className="h-4 w-4 text-success" />
                            : <MinusCircle className="h-4 w-4 text-muted-foreground" />}
                          <span>{t("result.signature")}</span>
                        </div>
                      </div>
                    );
                  })()}

                  {/* A failed operation can return no content. There is then nothing to show or to download. */}
                  {getResultFile(result) && (
                    <div data-testid="result-content">
                      <div className="flex items-center justify-between mb-2">
                        <h4 className="font-semibold flex items-center gap-2">
                          <FileText className="h-4 w-4" />
                          {operation === "extract" ? t("result.extractedXml") : operation === "convert-xml-to-pdf" ? t("result.generatedPdf") : t("result.validationReport")}
                        </h4>
                        <Button
                          variant="outline"
                          size="sm"
                          data-testid="download-result"
                          onClick={operation === "convert-xml-to-pdf" ? handleDownloadPDF : handleDownloadXML}
                          className="gap-2"
                        >
                          <Download className="h-4 w-4" />
                          {operation === "extract" ? t("result.downloadXml") : operation === "convert-xml-to-pdf" ? t("result.downloadPdf") : t("result.downloadReport")}
                        </Button>
                      </div>
                      <pre data-testid="result-content-text" className="bg-code-bg text-code-foreground p-4 rounded-lg overflow-x-auto text-xs">
                        {getResultFile(result)}
                      </pre>
                    </div>
                  )}

                  {result.diagnosticsErrorMessage && (
                    <div>
                      <h4 className="font-semibold mb-2">{t("result.diagnostics")}</h4>
                      <pre data-testid="result-diagnostics" className="bg-muted p-4 rounded-lg overflow-x-auto text-xs">
                        {result.diagnosticsErrorMessage}
                      </pre>
                    </div>
                  )}
                </Card>
              )}
            </div>
          </Card>
        </section>

        {/* Sample Files Section */}
        <section className="mb-12">
          <h2 className="text-2xl font-bold mb-6">{t("samples.title")}</h2>
          <Card className="p-6 bg-card/50 backdrop-blur-sm border-border/50">
            <div className="flex items-start gap-4">
              <div className="shrink-0">
                <FileText className="h-8 w-8 text-primary" />
              </div>
              <div className="flex-1">
                <h3 className="font-semibold text-lg mb-2">{t("samples.corpusTitle")}</h3>
                <p className="text-muted-foreground mb-4">
                  {t("samples.corpusDescription")}
                </p>
                <Button variant="outline" asChild>
                  <a href="https://github.com/ZUGFeRD/corpus" target="_blank" rel="noopener noreferrer"
                    className="inline-flex items-center gap-2">
                    <Download className="h-4 w-4" />
                    {t("samples.corpusLink")}
                  </a>
                </Button>
              </div>
            </div>
          </Card>
        </section>

        {/* API Documentation */}
        <section className="space-y-6">
          <h2 className="text-2xl font-bold">{t("apiDocs.title")}</h2>

          <Card className="overflow-hidden">
            <div className="bg-linear-to-r from-primary to-accent p-6">
              <h3 className="text-xl font-bold text-primary-foreground">{t("apiDocs.interactiveTitle")}</h3>
              <p className="mt-2 text-primary-foreground/90">
                {t("apiDocs.interactiveDescription")}
              </p>
            </div>
            <div className="p-6 space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <a
                  href="api/docs/swagger"
                  target="_blank"
                  rel="noopener noreferrer"
                  className="block"
                >
                  <Card className="p-6 hover:border-primary transition-colors cursor-pointer h-full">
                    <div className="flex items-start gap-4">
                      <div className="p-3 rounded-lg bg-primary/10">
                        <FileText className="h-6 w-6 text-primary" />
                      </div>
                      <div className="flex-1">
                        <h4 className="font-semibold text-lg mb-1">Swagger UI</h4>
                        <p className="text-sm text-muted-foreground mb-3">
                          {t("apiDocs.swaggerDescription")}
                        </p>
                        <span
                          className="text-xs font-mono text-primary">{getUrlInfo().siteUrl}/api/docs/swagger →</span>
                      </div>
                    </div>
                  </Card>
                </a>

                <a
                  href="api/docs/redoc"
                  target="_blank"
                  rel="noopener noreferrer"
                  className="block"
                >
                  <Card className="p-6 hover:border-primary transition-colors cursor-pointer h-full">
                    <div className="flex items-start gap-4">
                      <div className="p-3 rounded-lg bg-accent/10">
                        <FileText className="h-6 w-6 text-accent" />
                      </div>
                      <div className="flex-1">
                        <h4 className="font-semibold text-lg mb-1">ReDoc</h4>
                        <p className="text-sm text-muted-foreground mb-3">
                          {t("apiDocs.redocDescription")}
                        </p>
                        <span className="text-xs font-mono text-accent">{getUrlInfo().siteUrl}/api/docs/redoc →</span>
                      </div>
                    </div>
                  </Card>
                </a>
              </div>
            </div>
          </Card>
        </section>
      </main>

      {/* Licensing Section */}
      <section className="mt-12 mb-12">
        <div className="container mx-auto px-4 space-y-6">
          <h2 className="text-2xl font-bold">{t("licensing.title")}</h2>

          <Card className="overflow-hidden">
            <div className="bg-linear-to-r from-primary to-accent p-6">
              <h3 className="text-xl font-bold text-primary-foreground">{t("licensing.openSourceTitle")}</h3>
              <p className="mt-2 text-primary-foreground/90">
                {t("licensing.openSourceDescription")}
              </p>
            </div>

            <div className="p-6 space-y-6">
              {/* Project License */}
              <div>
                <h4 className="text-lg font-semibold mb-3">{t("licensing.projectLicenseTitle")}</h4>
                <div className="bg-muted p-4 rounded-lg text-sm space-y-2">
                  <p className="font-mono text-xs">MIT License</p>
                  <p className="font-mono text-xs">Copyright (c) 2026 Docentric</p>
                  <p className="text-muted-foreground mt-3">
                    Permission is hereby granted, free of charge, to any person obtaining a copy
                    of this software and associated documentation files (the "Software"), to deal
                    in the Software without restriction, including without limitation the rights
                    to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
                    copies of the Software, and to permit persons to whom the Software is
                    furnished to do so, subject to the following conditions:
                  </p>
                  <p className="text-muted-foreground mt-2">
                    The above copyright notice and this permission notice shall be included in
                    all copies or substantial portions of the Software.
                  </p>
                  <p className="text-muted-foreground mt-2">
                    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
                    IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
                    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
                    AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
                    LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
                    OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
                    THE SOFTWARE.
                  </p>
                </div>
              </div>

              {/* Third-Party License */}
              <div>
                <h4 className="text-lg font-semibold mb-3">{t("licensing.thirdPartyTitle")}</h4>
                <Card className="border-2">
                  <div className="p-4">
                    <div className="flex items-start gap-4">
                      <div className="p-3 rounded-lg bg-primary/10">
                        <FileText className="h-6 w-6 text-primary" />
                      </div>
                      <div className="flex-1">
                        <h5 className="font-semibold text-lg mb-2">Mustang project / Mustang-CLI</h5>
                        <p className="text-sm text-muted-foreground mb-3">
                          {t("licensing.mustangDescription")}
                        </p>
                        <div className="space-y-1 text-sm">
                          <p>
                            <span className="font-semibold">{t("licensing.projectLabel")}</span>{" "}
                            <a href="https://mustangproject.org/" target="_blank" rel="noopener noreferrer"
                              className="text-primary hover:underline">
                              https://mustangproject.org/
                            </a>
                          </p>
                          <p>
                            <span className="font-semibold">Mustang-CLI:</span>{" "}
                            <a href="https://www.mustangproject.org/commandline/" target="_blank"
                              rel="noopener noreferrer" className="text-primary hover:underline">
                              https://www.mustangproject.org/commandline/
                            </a>
                          </p>
                          <p>
                            <span className="font-semibold">{t("licensing.repositoryLabel")}</span>{" "}
                            <a href="https://github.com/ZUGFeRD/mustangproject" target="_blank"
                              rel="noopener noreferrer" className="text-primary hover:underline">
                              https://github.com/ZUGFeRD/mustangproject
                            </a>
                          </p>
                          <p>
                            <span className="font-semibold">{t("licensing.licenseLabel")}</span> Apache License 2.0
                          </p>
                          <p className="text-muted-foreground mt-2">
                            Copyright © 2013-2025 ZUGFeRD Association e.V.
                          </p>
                        </div>
                      </div>
                    </div>
                  </div>
                </Card>
              </div>

              {/* Acknowledgements */}
              <div>
                <h4 className="text-lg font-semibold mb-3">{t("licensing.acknowledgementsTitle")}</h4>
                <div className="bg-muted p-4 rounded-lg text-sm text-muted-foreground">
                  <p>
                    {t("licensing.acknowledgementsMustang")}
                  </p>
                  <p className="mt-2">
                    {t("licensing.acknowledgementsBundling")}
                  </p>
                </div>
              </div>

              {/* Kudos to Lovable */}
              <div>
                <h4 className="text-lg font-semibold mb-3">{t("licensing.lovableTitle")}</h4>
                <div className="bg-muted p-4 rounded-lg text-sm text-muted-foreground">
                  <p>
                    <Trans
                      i18nKey="licensing.lovableDescription"
                      components={{
                        weblink: (
                          <a href="https://lovable.dev/" target="_blank" rel="noopener noreferrer"
                            className="text-primary hover:underline" />
                        ),
                      }}
                    />
                  </p>
                </div>
              </div>
            </div>
          </Card>
        </div>
      </section>

      {/* Footer */}
      <footer className="mt-12 border-t border-border bg-card/50 backdrop-blur-xs">
        <div className="container mx-auto px-4 py-6 text-center text-sm text-muted-foreground">
          <p>{t("footer.text")}</p>
        </div>
      </footer>
    </div>
  );
};

export default Index;
