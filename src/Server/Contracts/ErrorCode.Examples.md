# ErrorCode Usage Examples

This document provides examples of how to use the `ErrorCode` enum in the ZuGFeRD Validator REST API.

## Overview

The `ErrorCode` enum contains these values:
- **`Success` (0)**: The operation completed.
- **`ExecutionError` (-1)**: The Mustang CLI failed and did not identify a more specific error.
- **Mustang CLI errors (1-27)**: Error types from the Mustang validator.
- **Custom application errors (1000+)**: Errors of this application.

## API Response Format

The responses of the file endpoints (`/api/pdf/*` and `/api/xml/*`) and the API error responses contain `success`, `errorCode`, `errorMessage` and `diagnosticsErrorMessage`. `GET /api/health` returns other fields, and the documentation pages under `/api/docs` are HTML. The `errorCode` field is serialized as the name of the enum value (for example `"InvalidFileFormat"`), not as a number.

### Invalid Invoice

When the Mustang CLI completes the validation, the API returns HTTP 200 with `errorCode` `Success`, also when the invoice is not valid. The `isValid` field gives the result, and `validationReport` contains the errors in the invoice:

```json
{
  "success": true,
  "errorCode": "Success",
  "errorMessage": "",
  "diagnosticsErrorMessage": null,
  "isValid": false,
  "validationReport": "<validation ...>...</validation>"
}
```

### File That Cannot Be Validated

When the Mustang CLI cannot validate the file, the API returns an error status code. Example for well-formed XML that is not an e-invoice:

```json
{
  "success": false,
  "errorCode": "InvalidFileFormat",
  "errorMessage": "File does not appear to be PDF or XML",
  "diagnosticsErrorMessage": "...",
  "isValid": false,
  "validationReport": "<validation ...>...</validation>"
}
```

### Request Error

Errors that the server detects before it runs the Mustang CLI contain only the common fields. Example for a request to an unknown `/api` route (HTTP 404):

```json
{
  "success": false,
  "errorCode": "InvalidRequest",
  "errorMessage": "The API endpoint does not exist.",
  "diagnosticsErrorMessage": null
}
```

### Diagnostics

`diagnosticsErrorMessage` contains the error output of the Mustang CLI when the file cannot be processed. Before the server sends this text, it removes Java stack frames and replaces file paths with placeholders. For a completed validation and for request errors, the value is `null`. The server logs the exit code and the length of the output at the Information level, and the full output at the Debug level.

The Mustang CLI adds the Java stack trace of an exception to the message in the report. The server removes these stack traces and replaces file paths in `validationReport` with placeholders. The structure of the report and the validation messages do not change.

## HTTP Status per Error Code

| HTTP status | Error codes |
|-------------|-------------|
| 200 | `Success` |
| 400 | `ExecutionError`, all Mustang CLI errors (1-27), `InvalidRequest` |
| 404, 405, 413, 415 | `InvalidRequest` |
| 408 | `ProcessingTimeout` |
| 500 | `UnknownError`, `InternalServerError` |

`ErrorCodeExtensions.ToHttpStatusCode` gives the status code for an error code. `ErrorCodeExtensions.FromHttpStatusCode` gives the error code for responses that the server creates without an endpoint handler (unknown route, wrong method, request too large, wrong content type, timeout).

## C# Usage Examples

### Getting a Friendly Error Message

```csharp
using Docentric.EInvoice.Validator.RestServer.Contracts;

var errorCode = ErrorCode.FileNotFound;
string friendlyMessage = errorCode.GetFriendlyMessage();
// Output: "File not found"
```

### Checking Error Type

```csharp
var errorCode = ErrorCode.SchematronRuleFailed;

if (errorCode.IsMustangError())
{
    Console.WriteLine("This is a Mustang CLI validation error");
}

if (errorCode.IsCustomError())
{
    Console.WriteLine("This is a custom application error");
}
```

### Creating a Validation Response

`Success` is a read-only property. It is `true` when `ErrorCode` is `ErrorCode.Success`. When `ErrorMessage` is empty, it returns the friendly message of the error code.

```csharp
var response = new FileValidationResponse
{
    ErrorCode = ErrorCode.XmlDataNotFound,
    ValidationReport = report
};
// response.Success is false.
// response.ErrorMessage is "XML data not found".
```

## Common Error Codes

Most Mustang CLI error types describe errors in the invoice content, for example `SchematronRuleFailed`, `ArithmeticalError` or `NotAPdfA3`. These errors are in `validationReport` only. The response `errorCode` stays `Success` and `isValid` is `false`.

Only these report error types stop the validation, and the API returns them as `errorCode` with HTTP 400: `FileNotFound` (1), `XmlDataNotFound` (3), `IoExceptionPdf` (7), `InvalidFileFormat` (8), `IoExceptionXml` (9), `NotAPdf` (20) and `GenericXmlValidationException` (22). The Mustang CLI reports type 5 ("File too small") for well-formed XML that is not an e-invoice, so the API returns `InvalidFileFormat` for it.

The Mustang CLI writes a finding as `<error>` or as `<exception>`, and the API reads both. Malformed XML gives `<exception type="8">`, so the API returns `InvalidFileFormat`. For a PDF without embedded XML, the Mustang CLI writes `<exception type="17">`, and the API returns `XmlDataNotFound`, the same as the extract endpoint. As `<error>`, type 17 (`ContextError`) is an error in the invoice content and stays in `validationReport` only.

### File-Related Errors
- `FileNotFound` (1): The specified file could not be found
- `FileTooSmall` (5): File is too small to be a valid ZuGFeRD/Factur-X document
- `InvalidFileFormat` (8): File doesn't appear to be PDF or XML

### PDF-Related Errors
- `NotAPdf` (20): File is not a valid PDF
- `NotAPdfA3` (23): PDF is not in PDF/A-3 format (required for ZuGFeRD)
- `VeraPdfException` (6): PDF validation failed

### XML/Schema Errors
- `XmlDataNotFound` (3): No invoice XML found in the PDF or XML file
- `SchemaValidationFailed` (18): XML doesn't conform to schema
- `SchematronRuleFailed` (4): Business rule validation failed

### Validation Errors
- `ArithmeticalError` (10): Calculated totals don't match document totals
- `En16931SchematronCheckFailed` (24): EN16931 standard validation failed
- `XRechnungSchematronValidationFailed` (27): XRechnung validation failed

### XMP Metadata Errors
- `XmpConformanceLevelNotFound` (11): Required conformance level not found
- `XmpVersionNotFound` (15): Required version not found
- `XmpDocumentTypeNotFound` (13): Required document type not found

### Custom Application Errors
- `UnknownError` (1000): Unspecified error
- `InvalidRequest` (1001): Invalid request parameters
- `ProcessingTimeout` (1002): Processing took too long
- `InternalServerError` (1003): Server error during processing

## JSON Serialization

Responses serialize `errorCode` as the name of the enum value because `BaseFileOperationResponse.ErrorCode` uses `JsonStringEnumConverter`. Clients must compare names (for example `"InvalidFileFormat"`), not numbers. No request accepts an error code.

## Error Code Reference Table

| Code | Name | Description |
|------|------|-------------|
| -1 | ExecutionError | Operation has failed |
| 0 | Success | Operation completed successfully |
| 1 | FileNotFound | File not found |
| 2 | AdditionalDataSchemaValidationFailed | Additional data schema validation failed |
| 3 | XmlDataNotFound | XML data not found |
| 4 | SchematronRuleFailed | Schematron rule failed |
| 5 | FileTooSmall | File too small |
| 6 | VeraPdfException | VeraPDF exception |
| 7 | IoExceptionPdf | IOException while processing PDF |
| 8 | InvalidFileFormat | File does not appear to be PDF or XML |
| 9 | IoExceptionXml | IOException while processing XML |
| 10 | ArithmeticalError | Calculated sums/totals do not match |
| 11-27 | [Various XMP/Validation Errors] | See code documentation |
| 1000+ | [Custom Application Errors] | Application-specific errors |

For the complete list of error codes and their descriptions, refer to the `ErrorCode` enum in the source code.
