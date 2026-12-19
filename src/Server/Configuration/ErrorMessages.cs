namespace Docentric.EInvoice.Validator.RestServer.Configuration;

/// <summary>
/// Contains the error messages that the API returns to clients.
/// </summary>
/// <remarks>
/// These messages must not contain exception messages, file paths or other internal details.
/// </remarks>
internal static class ErrorMessages
{
    internal const string MultipartFormDataRequired = "The request content type must be 'multipart/form-data'.";

    internal const string FileMissing = "The request does not contain a file in the 'file' form field.";

    internal const string NotXmlFile = "The uploaded file is not a valid XML file.";

    internal const string NotPdfFile = "The uploaded file is not a valid PDF file.";

    internal const string UnsupportedLanguageFormat = "The language '{0}' is not supported. Supported languages: {1}.";

    internal const string ValidatorUnavailable = "The validator is not available on the server. Check the server health endpoint.";

    internal const string ProcessingFailed = "The server could not process the request.";

    internal const string MustangFailed = "Mustang CLI could not process the uploaded file. See diagnosticsErrorMessage for details.";

    internal const string MustangUnexpectedResult = "Mustang CLI returned an unexpected result.";

    internal const string EmbeddedXmlNotFound = "The PDF file does not contain an embedded ZUGFeRD or Factur-X XML invoice.";

    internal const string ApiEndpointNotFound = "The API endpoint does not exist.";

    internal const string MethodNotAllowed = "The HTTP method is not allowed for this API endpoint.";

    internal const string RequestTooLarge = "The request body is too large.";

    internal const string UnsupportedMediaType = "The request content type is not supported. Use 'multipart/form-data'.";

    internal const string RequestTimeout = "The server did not complete the request in the allowed time.";

    /// <summary>
    /// Gets the error message for an error response that the server creates without an API handler.
    /// </summary>
    /// <param name="statusCode">The HTTP status code of the response.</param>
    /// <returns>The error message, or <see langword="null"/> to use the friendly message of the error code.</returns>
    internal static string? ForStatusCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status404NotFound => ApiEndpointNotFound,
        StatusCodes.Status405MethodNotAllowed => MethodNotAllowed,
        StatusCodes.Status408RequestTimeout => RequestTimeout,
        StatusCodes.Status413PayloadTooLarge => RequestTooLarge,
        StatusCodes.Status415UnsupportedMediaType => UnsupportedMediaType,
        StatusCodes.Status500InternalServerError => ProcessingFailed,
        _ => null,
    };
}
