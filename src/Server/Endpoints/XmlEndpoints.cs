using System.ComponentModel;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;

using Docentric.EInvoice.Validator.RestServer.Configuration;
using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.IO;
using Docentric.EInvoice.Validator.RestServer.Services;

using Microsoft.AspNetCore.Mvc;

namespace Docentric.EInvoice.Validator.RestServer.Endpoints;

/// <summary>
/// Provides extension methods for mapping XML-related API endpoints to an ASP.NET Core application's routing
/// configuration.
/// </summary>
public static class XmlEndpoints
{
    /// <summary>
    /// Maps XML-related endpoints to the specified endpoint route builder.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/> to add the routes to.</param>
    /// <returns>The <see cref="IEndpointRouteBuilder"/> so that additional calls can be chained.</returns>
    public static IEndpointRouteBuilder MapXmlEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints
            .MapGroup("/api/xml")
            .WithTags("Factur-X or UBL XML");

        group.MapPost("/validate", ValidateXmlHandler)
            .WithSummary("Validates a Factur-X or UBL XML file")
            .WithDescription("Validates the uploaded Factur-X or UBL XML invoice with Mustang CLI and returns the validation report. The server removes Java stack traces and file paths from the report. When the validation completes, the endpoint returns 200 with errorCode Success, and isValid shows the result, also for an invoice with validation errors. When the file cannot be validated as an e-invoice, the endpoint returns 400 with the error code of the problem. The HTTP status code always agrees with errorCode.")
            .Accepts<FileUploadRequest>("multipart/form-data")
            .DisableAntiforgery()
            .Produces<FileValidationResponse>(StatusCodes.Status200OK, "application/json")
            .Produces<FileValidationResponse>(StatusCodes.Status400BadRequest, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status408RequestTimeout, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status413PayloadTooLarge, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status415UnsupportedMediaType, "application/json")
            .Produces<FileValidationResponse>(StatusCodes.Status500InternalServerError, "application/json")
            .WithRequestTimeout(Constants.RequestTimeouts.LongRunningPolicy);

        group.MapPost("/convert-to-pdf", ConvertXmlToPdfHandler)
            .WithSummary("Converts a Factur-X or UBL XML file to PDF")
            .WithDescription("Converts the uploaded Factur-X or UBL XML invoice to a human-readable PDF using Mustang CLI. The optional language query parameter selects the output language. The HTTP status code always agrees with errorCode.")
            .Accepts<FileUploadRequest>("multipart/form-data")
            .DisableAntiforgery()
            .Produces<ConvertXmlToPdfResponse>(StatusCodes.Status200OK, "application/json")
            .Produces<ConvertXmlToPdfResponse>(StatusCodes.Status400BadRequest, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status408RequestTimeout, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status413PayloadTooLarge, "application/json")
            .Produces<BaseFileOperationResponse>(StatusCodes.Status415UnsupportedMediaType, "application/json")
            .Produces<ConvertXmlToPdfResponse>(StatusCodes.Status500InternalServerError, "application/json")
            .WithRequestTimeout(Constants.RequestTimeouts.LongRunningPolicy);

        return endpoints;
    }

    /// <summary>
    /// Handles validation of Factur-X or UBL XML files using the Mustang CLI validator.
    /// </summary>
    /// <param name="request">The HTTP request containing the uploaded file.</param>
    /// <param name="mustangCliService">The Mustang CLI service for executing commands.</param>
    /// <param name="uploadedFile">The file upload request with the XML file to validate.</param>
    /// <param name="loggerFactory">The logger factory for creating loggers.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>
    /// An <see cref="IResult"/> containing a <see cref="FileValidationResponse"/> with validation results,
    /// including whether the file is valid and a detailed validation report.
    /// </returns>
    /// <remarks>
    /// This endpoint validates Factur-X or UBL XML files by invoking the Mustang CLI tool as an external Java process.
    /// The validation report is returned as XML format within the response, without Java stack traces and file paths.
    /// </remarks>
    private static async Task<IResult> ValidateXmlHandler(HttpRequest request, MustangCliService mustangCliService, [FromForm] FileUploadRequest uploadedFile, ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        ILogger logger = loggerFactory.CreateLogger(nameof(XmlEndpoints));
        if (!request.HasFormContentType)
            return ApiResults.Error<FileValidationResponse>(ErrorCode.InvalidRequest, ErrorMessages.MultipartFormDataRequired);

        if (uploadedFile?.File is null)
            return ApiResults.Error<FileValidationResponse>(ErrorCode.InvalidRequest, ErrorMessages.FileMissing);

        if (!await FileTypeValidator.IsXmlAsync(uploadedFile.File, cancellationToken))
            return ApiResults.Error<FileValidationResponse>(ErrorCode.InvalidFileFormat, ErrorMessages.NotXmlFile);

        try
        {
            await using TemporaryUploadedFile temporaryFile = await TemporaryUploadedFile.CreateAsync(uploadedFile, cancellationToken);

            MustangCliResult mustangCliResult = await mustangCliService.ValidateAsync(temporaryFile.FilePath, cancellationToken);

            // Mustang CLI exits with -1 also for an invoice with validation errors, so ExecutionError is a completed validation.
            if (mustangCliResult.ErrorCode is not (ErrorCode.Success or ErrorCode.ExecutionError))
                return ApiResults.MustangFailure<FileValidationResponse>(mustangCliResult);

            string report = mustangCliResult.StandardOutput;
            if (string.IsNullOrWhiteSpace(report))
                return ApiResults.UnreadableReport<FileValidationResponse>(mustangCliResult);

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
                return ApiResults.UnreadableReport<FileValidationResponse>(mustangCliResult);
            }

            ErrorCode errorCode = inputError ?? ErrorCode.Success;
            return Results.Json(new FileValidationResponse
            {
                ErrorCode = errorCode,
                IsValid = errorCode == ErrorCode.Success && statuses.Overall == "valid",
                ValidationReport = sanitizedReport,
                DiagnosticsErrorMessage = errorCode != ErrorCode.Success ? ApiResults.GetDiagnostics(mustangCliResult) : null
            }, statusCode: errorCode.ToHttpStatusCode());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to validate the uploaded XML file.");
            return ApiResults.Error<FileValidationResponse>(ErrorCode.InternalServerError, ErrorMessages.ProcessingFailed);
        }
    }

    /// <summary>
    /// Handles conversion of Factur-X or UBL XML files to PDF documents using the Mustang CLI tool.
    /// </summary>
    /// <param name="request">The HTTP request containing the uploaded file.</param>
    /// <param name="mustangCliService">The Mustang CLI service for executing commands.</param>
    /// <param name="uploadedFile">The file upload request with the XML file to convert.</param>
    /// <param name="language">The optional output language (en, fr or de). Defaults to en.</param>
    /// <param name="loggerFactory">The logger factory for creating loggers.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>
    /// An <see cref="IResult"/> containing a <see cref="ConvertXmlToPdfResponse"/> with the generated PDF content
    /// if successful, or an error message if conversion fails.
    /// </returns>
    /// <remarks>
    /// This endpoint converts Factur-X or UBL XML invoice data to a PDF document by invoking the Mustang CLI tool
    /// as an external Java process. The generated PDF file is automatically cleaned up after reading.
    /// </remarks>
    private static async Task<IResult> ConvertXmlToPdfHandler(HttpRequest request, MustangCliService mustangCliService, [FromForm] FileUploadRequest uploadedFile, ILoggerFactory loggerFactory, CancellationToken cancellationToken, [FromQuery, Description("Output language of the generated PDF: en, fr or de. Defaults to en.")] string? language = null)
    {
        ILogger logger = loggerFactory.CreateLogger(nameof(XmlEndpoints));
        if (!request.HasFormContentType)
            return ApiResults.Error<ConvertXmlToPdfResponse>(ErrorCode.InvalidRequest, ErrorMessages.MultipartFormDataRequired);

        if (!string.IsNullOrWhiteSpace(language) && !MustangCliService.SupportedLanguages.Contains(language))
            return ApiResults.Error<ConvertXmlToPdfResponse>(
                ErrorCode.InvalidRequest,
                string.Format(CultureInfo.InvariantCulture, ErrorMessages.UnsupportedLanguageFormat, language, string.Join(", ", MustangCliService.SupportedLanguages)));

        if (uploadedFile?.File is null)
            return ApiResults.Error<ConvertXmlToPdfResponse>(ErrorCode.InvalidRequest, ErrorMessages.FileMissing);

        if (!await FileTypeValidator.IsXmlAsync(uploadedFile.File, cancellationToken))
            return ApiResults.Error<ConvertXmlToPdfResponse>(ErrorCode.InvalidFileFormat, ErrorMessages.NotXmlFile);

        string? outputPdf = null;

        try
        {
            await using TemporaryUploadedFile temporaryFile = await TemporaryUploadedFile.CreateAsync(uploadedFile, cancellationToken);

            outputPdf = Path.ChangeExtension(temporaryFile.FilePath, ".pdf");

            MustangCliResult mustangCliResult = await mustangCliService.ConvertXmlToPdfAsync(temporaryFile.FilePath, outputPdf, language, cancellationToken);

            if (mustangCliResult.ErrorCode != ErrorCode.Success)
                return ApiResults.MustangFailure<ConvertXmlToPdfResponse>(mustangCliResult);

            if (!File.Exists(outputPdf))
            {
                logger.LogError("Mustang CLI finished without an error, but did not create the PDF file.");
                return ApiResults.Error<ConvertXmlToPdfResponse>(ErrorCode.UnknownError, ErrorMessages.MustangUnexpectedResult, ApiResults.GetDiagnostics(mustangCliResult));
            }

            return Results.Json(new ConvertXmlToPdfResponse
            {
                ErrorCode = ErrorCode.Success,
                Pdf = await File.ReadAllBytesAsync(outputPdf, cancellationToken)
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to convert the uploaded XML file to PDF.");
            return ApiResults.Error<ConvertXmlToPdfResponse>(ErrorCode.InternalServerError, ErrorMessages.ProcessingFailed);
        }
        finally
        {
            if (outputPdf != null && File.Exists(outputPdf))
            {
                try
                {
                    File.Delete(outputPdf);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error during cleanup of temporary PDF file on the path: {Path}.", outputPdf);
                    // Ignore any errors during cleanup
                }
            }
        }
    }
}
