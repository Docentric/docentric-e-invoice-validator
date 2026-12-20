using System.Xml;
using System.Xml.Linq;

using Docentric.EInvoice.Validator.RestServer.Configuration;
using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.IO;
using Docentric.EInvoice.Validator.RestServer.Services;

using Microsoft.AspNetCore.Mvc;

namespace Docentric.EInvoice.Validator.RestServer.Endpoints;

/// <summary>
/// Provides extension methods for mapping PDF-related API endpoints to an ASP.NET Core application's routing
/// configuration.
/// </summary>
public static class PdfEndpoints
{
    /// <summary>
    /// Maps PDF-related endpoints to the specified endpoint route builder.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/> to add the routes to.</param>
    /// <returns>The <see cref="IEndpointRouteBuilder"/> so that additional calls can be chained.</returns>
    public static IEndpointRouteBuilder MapPdfEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints
            .MapGroup("/api/pdf")
            .WithTags("ZuGFeRD PDF");

        group.MapPost("/validate-zugferd", ValidateZuGFeRDPdfHandler)
            .WithSummary("Validates a ZuGFeRD PDF file")
            .WithDescription("Validates the uploaded ZuGFeRD or Factur-X PDF, including its embedded XML, with Mustang CLI and returns the validation report. The server removes Java stack traces and file paths from the report. When the validation completes, the endpoint returns 200 with errorCode Success, and isValid, isPdfValid, isXmlValid and isSignatureValid show the result, also for an invoice with validation errors. When the file cannot be validated as an e-invoice, the endpoint returns 400 with the error code of the problem, and isValid is false. isPdfValid, isXmlValid and isSignatureValid always show the section results of the report. The HTTP status code always agrees with errorCode.")
            .Accepts<FileUploadRequest>("multipart/form-data")
            .DisableAntiforgery()
            .Produces<PdfFileValidationResponse>(StatusCodes.Status200OK, "application/json")
            .Produces<PdfFileValidationResponse>(StatusCodes.Status400BadRequest, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status408RequestTimeout, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status413PayloadTooLarge, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status415UnsupportedMediaType, "application/json")
            .Produces<PdfFileValidationResponse>(StatusCodes.Status500InternalServerError, "application/json")
            .WithRequestTimeout(Constants.RequestTimeouts.LongRunningPolicy);

        group.MapPost("/extract-zugferd-xml", ExtractZuGFeRDXmlHandler)
            .WithSummary("Extracts the XML from a ZuGFeRD PDF file")
            .WithDescription("Extracts the embedded Factur-X or ZuGFeRD XML invoice from the uploaded PDF using Mustang CLI. Returns 400 with errorCode XmlDataNotFound when the PDF does not contain an embedded invoice.")
            .Accepts<FileUploadRequest>("multipart/form-data")
            .DisableAntiforgery()
            .Produces<ExtractXmlFromPdfResponse>(StatusCodes.Status200OK, "application/json")
            .Produces<ExtractXmlFromPdfResponse>(StatusCodes.Status400BadRequest, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status408RequestTimeout, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status413PayloadTooLarge, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status415UnsupportedMediaType, "application/json")
            .Produces<ExtractXmlFromPdfResponse>(StatusCodes.Status500InternalServerError, "application/json")
            .WithRequestTimeout(Constants.RequestTimeouts.LongRunningPolicy);

        return endpoints;
    }

    /// <summary>
    /// Handles validation of ZuGFeRD PDF files using the Mustang CLI validator.
    /// </summary>
    /// <param name="request">The HTTP request containing the uploaded file.</param>
    /// <param name="mustangCliService">The Mustang CLI service for executing commands.</param>
    /// <param name="uploadedFile">The file upload request with the PDF file to validate.</param>
    /// <param name="loggerFactory">The logger factory for creating loggers.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>
    /// An <see cref="IResult"/> containing a <see cref="PdfFileValidationResponse"/> with validation results,
    /// including whether the file is valid, signature status, and a detailed validation report.
    /// </returns>
    /// <remarks>
    /// This endpoint validates ZuGFeRD PDF files by invoking the Mustang CLI tool as an external Java process.
    /// The validation report is returned as XML format within the response, without Java stack traces and file paths.
    /// </remarks>
    private static async Task<IResult> ValidateZuGFeRDPdfHandler(HttpRequest request, MustangCliService mustangCliService, [FromForm] FileUploadRequest uploadedFile, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        ILogger logger = loggerFactory.CreateLogger(nameof(ValidateZuGFeRDPdfHandler));
        if (!request.HasFormContentType)
            return ApiResults.Error<PdfFileValidationResponse>(ErrorCode.InvalidRequest, ErrorMessages.MultipartFormDataRequired);

        if (uploadedFile?.File is null)
            return ApiResults.Error<PdfFileValidationResponse>(ErrorCode.InvalidRequest, ErrorMessages.FileMissing);

        if (!await FileTypeValidator.IsPdfAsync(uploadedFile.File, cancellationToken))
            return ApiResults.Error<PdfFileValidationResponse>(ErrorCode.InvalidFileFormat, ErrorMessages.NotPdfFile);

        try
        {
            await using TemporaryUploadedFile temporaryFile = await TemporaryUploadedFile.CreateAsync(uploadedFile, cancellationToken);

            MustangCliResult mustangCliResult = await mustangCliService.ValidateAsync(temporaryFile.FilePath, cancellationToken);

            // Mustang CLI exits with -1 also for an invoice with validation errors, so ExecutionError is a completed validation.
            if (mustangCliResult.ErrorCode is not (ErrorCode.Success or ErrorCode.ExecutionError))
                return ApiResults.MustangFailure<PdfFileValidationResponse>(mustangCliResult);

            string report = mustangCliResult.StandardOutput;
            if (string.IsNullOrWhiteSpace(report))
                return ApiResults.UnreadableReport<PdfFileValidationResponse>(mustangCliResult);

            MustangValidationStatuses statuses;
            ErrorCode? inputError;
            string sanitizedReport;
            try
            {
                XDocument reportDocument = XDocument.Parse(report, LoadOptions.PreserveWhitespace);
                statuses = MustangValidationReportParser.Parse(reportDocument);
                inputError = MustangValidationReportParser.FindInputError(reportDocument);

                // Sanitize changes the document, so it must run after the statuses and the input error are read.
                sanitizedReport = MustangReportSanitizer.Sanitize(reportDocument, report);
            }
            catch (XmlException ex)
            {
                logger.LogError(ex, "Failed to parse Mustang CLI XML output");
                return ApiResults.UnreadableReport<PdfFileValidationResponse>(mustangCliResult);
            }

            ErrorCode errorCode = inputError ?? ErrorCode.Success;
            bool isCompleted = errorCode == ErrorCode.Success;
            var result = new PdfFileValidationResponse
            {
                ErrorCode = errorCode,
                // An input error stops the validation, so the overall result cannot be valid. The section
                // results stay, because a section that Mustang CLI completed is still correct.
                IsValid = isCompleted && statuses.Overall == "valid",
                IsPdfValid = statuses.Pdf == "valid",
                IsXmlValid = statuses.Xml == "valid",
                IsSignatureValid = statuses.Signature == "valid",
                ValidationReport = sanitizedReport,
                DiagnosticsErrorMessage = isCompleted ? null : ApiResults.GetDiagnostics(mustangCliResult)
            };

            return Results.Json(result, statusCode: errorCode.ToHttpStatusCode());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to validate ZuGFeRD PDF file");
            return ApiResults.Error<PdfFileValidationResponse>(ErrorCode.InternalServerError, ErrorMessages.ProcessingFailed);
        }
    }

    /// <summary>
    /// Handles extraction of embedded ZuGFeRD XML invoice data from PDF files using the Mustang CLI tool.
    /// </summary>
    /// <param name="request">The HTTP request containing the uploaded file.</param>
    /// <param name="mustangCliService">The Mustang CLI service for executing commands.</param>
    /// <param name="uploadedFile">The file upload request with the PDF file to extract XML from.</param>
    /// <param name="loggerFactory">The logger factory for creating loggers.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>
    /// An <see cref="IResult"/> containing an <see cref="ExtractXmlFromPdfResponse"/> with the extracted XML content
    /// if successful, or an error message if extraction fails.
    /// </returns>
    /// <remarks>
    /// This endpoint extracts the embedded ZuGFeRD XML invoice data from a PDF file by invoking the Mustang CLI tool
    /// as an external Java process. The extracted XML file is automatically cleaned up after reading.
    /// </remarks>
    private static async Task<IResult> ExtractZuGFeRDXmlHandler(HttpRequest request, MustangCliService mustangCliService, [FromForm] FileUploadRequest uploadedFile, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        ILogger logger = loggerFactory.CreateLogger(nameof(ExtractZuGFeRDXmlHandler));
        if (!request.HasFormContentType)
            return ApiResults.Error<ExtractXmlFromPdfResponse>(ErrorCode.InvalidRequest, ErrorMessages.MultipartFormDataRequired);

        if (uploadedFile?.File is null)
            return ApiResults.Error<ExtractXmlFromPdfResponse>(ErrorCode.InvalidRequest, ErrorMessages.FileMissing);

        if (!await FileTypeValidator.IsPdfAsync(uploadedFile.File, cancellationToken))
            return ApiResults.Error<ExtractXmlFromPdfResponse>(ErrorCode.InvalidFileFormat, ErrorMessages.NotPdfFile);

        string? outputXml = null;

        try
        {
            await using TemporaryUploadedFile temporaryFile = await TemporaryUploadedFile.CreateAsync(uploadedFile, cancellationToken);

            outputXml = Path.ChangeExtension(temporaryFile.FilePath, ".xml");

            MustangCliResult mustangCliResult = await mustangCliService.ExtractXmlAsync(temporaryFile.FilePath, outputXml, cancellationToken);

            if (mustangCliResult.ErrorCode != ErrorCode.Success)
                return ApiResults.MustangFailure<ExtractXmlFromPdfResponse>(mustangCliResult);

            // Mustang CLI exits with code 0 and does not create the output file when the PDF has no embedded invoice.
            string? xml = File.Exists(outputXml)
                ? await File.ReadAllTextAsync(outputXml, cancellationToken)
                : null;

            if (string.IsNullOrWhiteSpace(xml))
                return ApiResults.Error<ExtractXmlFromPdfResponse>(ErrorCode.XmlDataNotFound, ErrorMessages.EmbeddedXmlNotFound, ApiResults.GetDiagnostics(mustangCliResult));

            return Results.Json(new ExtractXmlFromPdfResponse
            {
                ErrorCode = ErrorCode.Success,
                Xml = xml
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to extract XML from ZuGFeRD PDF file");
            return ApiResults.Error<ExtractXmlFromPdfResponse>(ErrorCode.InternalServerError, ErrorMessages.ProcessingFailed);
        }
        finally
        {
            if (outputXml != null && File.Exists(outputXml))
            {
                try
                {
                    File.Delete(outputXml);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error during cleanup of temporary XML file on the path: {Path}.", outputXml);
                    // Ignore any errors during cleanup
                }
            }
        }
    }
}
