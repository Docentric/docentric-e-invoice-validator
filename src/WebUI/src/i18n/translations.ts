/**
 * User interface texts in English. These keys define the shape of every other language.
 */
export const en = {
  "language.label": "Language",

  "header.taglinePrefix": "A lightweight REST API wrapper around the",
  "header.taglineLink": "Mustang-Project CLI",
  "header.taglineSuffix":
    "for validating ZuGFeRD, Factur-X and UBL documents. Fast, reliable, and easy to integrate.",

  "health.checking": "Checking...",
  "health.available": "Available ({version})",
  "health.notAvailable": "Not available",

  "tester.title": "Test your ZuGFeRD, Factur-X or UBL e-Invoices",
  "tester.subtitle": "Upload, validate, extract or convert files",
  "tester.simulationMode": "Simulation Mode",

  "upload.dropHere": "Drop your file here or click to browse",
  "upload.supported": "Supports PDF and XML files",

  "operation.select": "Select Operation",
  "operation.validatePdf": "Validate PDF",
  "operation.validatePdfHint": "ZuGFeRD PDF validation",
  "operation.validateXml": "Validate XML",
  "operation.validateXmlHint": "Factur-X or UBL XML validation",
  "operation.extract": "Extract XML from PDF",
  "operation.extractHint": "Extract XML from ZuGFeRD PDF",
  "operation.convert": "Convert XML to PDF",
  "operation.convertHint": "Convert Factur-X or UBL to PDF",

  "action.processing": "Processing...",

  "result.valid": "valid",
  "result.invalid": "invalid",
  "result.xmlInvoice": "XML invoice",
  "result.pdfAWarningOnly": "(warning only - valid under BR-FX-DE-03)",
  "result.signature": "Signature",
  "result.extractedXml": "Extracted XML",
  "result.generatedPdfBase64": "Generated PDF document in base64 encoding",
  "result.validationReport": "Validation report",
  "result.diagnostics": "Diagnostics",

  "download.xml": "Download e-Invoice XML",
  "download.pdf": "Download Invoice PDF",
  "download.report": "Download validation report XML",

  "samples.title": "Sample Files",
  "samples.corpusTitle": "ZUGFeRD Sample Corpus",
  "samples.corpusText":
    "Access a comprehensive collection of sample files including ZUGFeRD, Factur-X, and UBL formats to test the validator with real-world examples.",
  "samples.corpusLink": "View Sample Files on GitHub",

  "api.title": "API Documentation",
  "api.interactiveTitle": "Interactive API Documentation",
  "api.interactiveText": "Explore and test all API endpoints with our interactive documentation",
  "api.swaggerText": "Interactive API explorer with request/response examples",
  "api.redocText": "Clean, responsive API documentation viewer",

  "license.title": "Licensing Information",
  "license.openSourceTitle": "Open Source Licenses",
  "license.openSourceText": "This project and its dependencies are licensed under open source licenses",
  "license.projectLicenseTitle": "Project License (MIT)",
  "license.thirdPartyTitle": "Third-Party Components",
  "license.mustangText":
    "This project integrates with the Mustang project CLI for ZUGFeRD/Factur-X/UBL validation and PDF/A processing.",
  "license.projectLabel": "Project:",
  "license.repositoryLabel": "Repository:",
  "license.licenseLabel": "License:",
  "license.acknowledgementsTitle": "Acknowledgements",
  "license.acknowledgementsText1":
    "We gratefully acknowledge the Mustang project team and the ZUGFeRD Association for their excellent work in creating and maintaining the Mustang-CLI tool, which enables validation, extraction, and processing of ZUGFeRD/UBL/Factur-X documents.",
  "license.acknowledgementsText2":
    "If you bundle the Mustang-CLI JAR or Docker image with this project, the full Apache License 2.0 text should be included in your distribution.",
  "license.lovableTitle": "Kudos to Lovable",
  "license.lovablePrefix": "Special thanks to the",
  "license.lovableLink": "Lovable platform",
  "license.lovableSuffix":
    "for accelerating development, improving code quality, and making the overall project experience smoother and more enjoyable.",

  "footer.text": "Docentric ZuGFeRD, Factur-X and UBL Document Validator",

  "notFound.message": "Oops! Page not found",
  "notFound.returnHome": "Return to Home",

  "toast.downloaded": "Downloaded",
  "toast.pdfDownloaded": "PDF file has been downloaded successfully",
  "toast.xmlDownloaded": "XML file has been downloaded successfully",
  "toast.simulationComplete": "🧪 Simulation Complete",
  "toast.simulationDescription": "Mock {operation} result generated in {duration}ms",
  "toast.noFileTitle": "No file selected",
  "toast.noFileDescription": "Please select a PDF or XML file",
  "toast.invalidFileTypeTitle": "Invalid file type",
  "toast.invalidFileTypeXml": "Please select an XML file for XML validation",
  "toast.invalidFileTypePdf": "Please select a PDF file for this operation",
  "toast.pdfValidation": "PDF Validation",
  "toast.xmlValidation": "XML Validation",
  "toast.xmlExtraction": "XML Extraction",
  "toast.xmlToPdfConversion": "XML to PDF Conversion",
  "toast.xmlExtracted": "XML extracted successfully from {file} ({size} KB) in {time}",
  "toast.xmlExtractFailed": "XML extraction failed after {time}. {error}",
  "toast.pdfGenerated": "PDF generated successfully from {file} ({size} KB) in {time}",
  "toast.pdfGenerateFailed": "PDF generation failed after {time}. {error}",
  "toast.fileInvalid": "{file} ({size} KB) is invalid. Processed in {time}",
  "toast.fileValidWithPdfWarnings":
    "{file} ({size} KB) is valid. PDF/A-3 has warnings (BR-FX-DE-03). Processed in {time}",
  "toast.fileValid": "{file} ({size} KB) is valid. Processed in {time}",
  "toast.xmlValidationFailed": "{file} ({size} KB) validation failed. Processed in {time}",
  "toast.errorCode": "Error code: {code}",
  "toast.operationFailed": "Operation Failed",
  "toast.operationFailedFallback": "Operation failed",
  "toast.operationFailedDescription": "{error} (after {time})",
} as const;

/** Key of a user interface text. */
export type TranslationKey = keyof typeof en;

/** Values that replace the {placeholders} of a translated text. */
export type TranslationParams = Record<string, string | number>;

/**
 * User interface texts in German. A key that is missing here fails the build.
 */
export const de: Record<TranslationKey, string> = {
  "language.label": "Sprache",

  "header.taglinePrefix": "Ein schlanker REST-API-Wrapper um die",
  "header.taglineLink": "Mustang-Project CLI",
  "header.taglineSuffix":
    "zum Validieren von ZuGFeRD-, Factur-X- und UBL-Dokumenten. Schnell, zuverlässig und einfach zu integrieren.",

  "health.checking": "Wird geprüft ...",
  "health.available": "Verfügbar ({version})",
  "health.notAvailable": "Nicht verfügbar",

  "tester.title": "Testen Sie Ihre ZuGFeRD-, Factur-X- oder UBL-E-Rechnungen",
  "tester.subtitle": "Dateien hochladen, validieren, extrahieren oder konvertieren",
  "tester.simulationMode": "Simulationsmodus",

  "upload.dropHere": "Datei hier ablegen oder klicken zum Auswählen",
  "upload.supported": "Unterstützt PDF- und XML-Dateien",

  "operation.select": "Vorgang auswählen",
  "operation.validatePdf": "PDF validieren",
  "operation.validatePdfHint": "Validierung von ZuGFeRD-PDF",
  "operation.validateXml": "XML validieren",
  "operation.validateXmlHint": "Validierung von Factur-X- oder UBL-XML",
  "operation.extract": "XML aus PDF extrahieren",
  "operation.extractHint": "XML aus ZuGFeRD-PDF extrahieren",
  "operation.convert": "XML in PDF umwandeln",
  "operation.convertHint": "Factur-X oder UBL in PDF umwandeln",

  "action.processing": "Wird verarbeitet ...",

  "result.valid": "gültig",
  "result.invalid": "ungültig",
  "result.xmlInvoice": "XML-Rechnung",
  "result.pdfAWarningOnly": "(nur Warnung - gültig nach BR-FX-DE-03)",
  "result.signature": "Signatur",
  "result.extractedXml": "Extrahiertes XML",
  "result.generatedPdfBase64": "Erzeugtes PDF-Dokument in Base64-Kodierung",
  "result.validationReport": "Validierungsbericht",
  "result.diagnostics": "Diagnose",

  "download.xml": "E-Rechnung-XML herunterladen",
  "download.pdf": "Rechnungs-PDF herunterladen",
  "download.report": "Validierungsbericht herunterladen",

  "samples.title": "Beispieldateien",
  "samples.corpusTitle": "ZUGFeRD-Beispielkorpus",
  "samples.corpusText":
    "Eine umfangreiche Sammlung von Beispieldateien in den Formaten ZUGFeRD, Factur-X und UBL. Damit testen Sie den Validator mit realistischen Beispielen.",
  "samples.corpusLink": "Beispieldateien auf GitHub ansehen",

  "api.title": "API-Dokumentation",
  "api.interactiveTitle": "Interaktive API-Dokumentation",
  "api.interactiveText": "Alle API-Endpunkte in der interaktiven Dokumentation ansehen und testen",
  "api.swaggerText": "Interaktiver API-Explorer mit Beispielanfragen und Beispielen für Antworten",
  "api.redocText": "Übersichtlicher, responsiver Betrachter für die API-Dokumentation",

  "license.title": "Lizenzinformationen",
  "license.openSourceTitle": "Open-Source-Lizenzen",
  "license.openSourceText": "Dieses Projekt und seine Abhängigkeiten stehen unter Open-Source-Lizenzen",
  "license.projectLicenseTitle": "Lizenz des Projekts (MIT)",
  "license.thirdPartyTitle": "Komponenten von Dritten",
  "license.mustangText":
    "Dieses Projekt nutzt die CLI des Mustang-Projekts für die ZUGFeRD-, Factur-X- und UBL-Validierung sowie für die PDF/A-Verarbeitung.",
  "license.projectLabel": "Projekt:",
  "license.repositoryLabel": "Repository:",
  "license.licenseLabel": "Lizenz:",
  "license.acknowledgementsTitle": "Danksagung",
  "license.acknowledgementsText1":
    "Wir danken dem Team des Mustang-Projekts und der ZUGFeRD Association e.V. für ihre gute Arbeit an der Mustang-CLI. Das Werkzeug ermöglicht die Validierung, Extraktion und Verarbeitung von ZUGFeRD-, UBL- und Factur-X-Dokumenten.",
  "license.acknowledgementsText2":
    "Wenn Sie die JAR-Datei oder das Docker-Image der Mustang-CLI mit diesem Projekt ausliefern, dann legen Sie bitte den vollständigen Text der Apache License 2.0 bei.",
  "license.lovableTitle": "Dank an Lovable",
  "license.lovablePrefix": "Besonderen Dank an die",
  "license.lovableLink": "Plattform Lovable",
  "license.lovableSuffix":
    "für die schnellere Entwicklung, die bessere Code-Qualität und einen insgesamt angenehmeren Projektverlauf.",

  "footer.text": "Docentric Dokumenten-Validator für ZuGFeRD, Factur-X und UBL",

  "notFound.message": "Seite nicht gefunden",
  "notFound.returnHome": "Zurück zur Startseite",

  "toast.downloaded": "Heruntergeladen",
  "toast.pdfDownloaded": "PDF-Datei wurde heruntergeladen",
  "toast.xmlDownloaded": "XML-Datei wurde heruntergeladen",
  "toast.simulationComplete": "🧪 Simulation abgeschlossen",
  "toast.simulationDescription": "Mock-Ergebnis für {operation} in {duration} ms erzeugt",
  "toast.noFileTitle": "Keine Datei ausgewählt",
  "toast.noFileDescription": "Bitte wählen Sie eine PDF- oder XML-Datei aus",
  "toast.invalidFileTypeTitle": "Unzulässiger Dateityp",
  "toast.invalidFileTypeXml": "Bitte wählen Sie für die XML-Validierung eine XML-Datei aus",
  "toast.invalidFileTypePdf": "Bitte wählen Sie für diesen Vorgang eine PDF-Datei aus",
  "toast.pdfValidation": "PDF-Validierung",
  "toast.xmlValidation": "XML-Validierung",
  "toast.xmlExtraction": "XML-Extraktion",
  "toast.xmlToPdfConversion": "Umwandlung von XML in PDF",
  "toast.xmlExtracted": "XML erfolgreich aus {file} ({size} KB) extrahiert, Dauer {time}",
  "toast.xmlExtractFailed": "XML-Extraktion nach {time} fehlgeschlagen. {error}",
  "toast.pdfGenerated": "PDF erfolgreich aus {file} ({size} KB) erzeugt, Dauer {time}",
  "toast.pdfGenerateFailed": "PDF-Erzeugung nach {time} fehlgeschlagen. {error}",
  "toast.fileInvalid": "{file} ({size} KB) ist ungültig. Dauer: {time}",
  "toast.fileValidWithPdfWarnings":
    "{file} ({size} KB) ist gültig. PDF/A-3 hat Warnungen (BR-FX-DE-03). Dauer: {time}",
  "toast.fileValid": "{file} ({size} KB) ist gültig. Dauer: {time}",
  "toast.xmlValidationFailed": "Validierung von {file} ({size} KB) ist fehlgeschlagen. Dauer: {time}",
  "toast.errorCode": "Fehlercode: {code}",
  "toast.operationFailed": "Vorgang fehlgeschlagen",
  "toast.operationFailedFallback": "Vorgang fehlgeschlagen",
  "toast.operationFailedDescription": "{error} (nach {time})",
};

/** All supported languages with their texts. */
export const translations = { en, de } as const;

/** Code of a supported language. */
export type LanguageCode = keyof typeof translations;

/** Languages offered in the language switch, with the short label shown on the button. */
export const languageOptions: { code: LanguageCode; label: string }[] = [
  { code: "en", label: "EN" },
  { code: "de", label: "DE" },
];
