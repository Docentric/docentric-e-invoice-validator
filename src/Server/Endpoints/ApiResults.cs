using Docentric.EInvoice.Validator.RestServer.Configuration;
using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Endpoints;

/// <summary>
/// Creates the JSON error responses of the API. The HTTP status code always agrees with the error code.
/// </summary>
internal static class ApiResults
{
    /// <summary>
    /// Creates an error response.
    /// </summary>
    /// <typeparam name="TResponse">The response type of the endpoint.</typeparam>
    /// <param name="errorCode">The error code.</param>
    /// <param name="errorMessage">The error message. When <see langword="null"/>, the friendly message of the error code is used.</param>
    /// <param name="diagnosticsErrorMessage">Additional diagnostics for the client, or <see langword="null"/>.</param>
    /// <returns>A JSON result with the HTTP status code of <paramref name="errorCode"/>.</returns>
    internal static IResult Error<TResponse>(ErrorCode errorCode, string? errorMessage, string? diagnosticsErrorMessage = null)
        where TResponse : BaseFileOperationResponse, new()
        => Results.Json(
            new TResponse
            {
                ErrorCode = errorCode,
                ErrorMessage = errorMessage ?? string.Empty,
                DiagnosticsErrorMessage = diagnosticsErrorMessage
            },
            statusCode: errorCode.ToHttpStatusCode());

    /// <summary>
    /// Creates an error response for a Mustang CLI process that did not start or did not complete successfully.
    /// </summary>
    /// <typeparam name="TResponse">The response type of the endpoint.</typeparam>
    /// <param name="result">The Mustang CLI result.</param>
    /// <returns>A JSON result with the error code of <paramref name="result"/>.</returns>
    internal static IResult MustangFailure<TResponse>(MustangCliResult result)
        where TResponse : BaseFileOperationResponse, new()
    {
        if (result.ProcessStartFailed)
            return Error<TResponse>(ErrorCode.InternalServerError, ErrorMessages.ValidatorUnavailable);

        string errorMessage = result.ErrorCode == ErrorCode.ExecutionError
            ? ErrorMessages.MustangFailed
            : ErrorMessages.MustangUnexpectedResult;

        return Error<TResponse>(result.ErrorCode, errorMessage, GetDiagnostics(result));
    }

    /// <summary>
    /// Creates an error response for a Mustang CLI validation that did not write a readable report.
    /// </summary>
    /// <typeparam name="TResponse">The response type of the endpoint.</typeparam>
    /// <param name="result">The Mustang CLI result.</param>
    /// <returns>
    /// A JSON result with <see cref="ErrorCode.UnknownError"/> when Mustang CLI reported success,
    /// or with the error code of <paramref name="result"/> when it failed.
    /// </returns>
    internal static IResult UnreadableReport<TResponse>(MustangCliResult result)
        where TResponse : BaseFileOperationResponse, new()
        => result.ErrorCode == ErrorCode.Success
            ? Error<TResponse>(ErrorCode.UnknownError, ErrorMessages.MustangUnexpectedResult, GetDiagnostics(result))
            : MustangFailure<TResponse>(result);

    /// <summary>
    /// Gets the diagnostics of a Mustang CLI result that the client can see.
    /// </summary>
    /// <param name="result">The Mustang CLI result.</param>
    /// <returns>The sanitized standard error output, or <see langword="null"/> when it is empty.</returns>
    internal static string? GetDiagnostics(MustangCliResult result)
        => MustangDiagnosticsSanitizer.Sanitize(result.StandardError);

    /// <summary>
    /// Writes an error response for an HTTP status code that the server sets without an API handler.
    /// </summary>
    /// <param name="context">The HTTP context. Its response status code must already be set.</param>
    /// <returns>A task that completes when the response is written.</returns>
    internal static Task WriteStatusCodeErrorAsync(HttpContext context)
    {
        int statusCode = context.Response.StatusCode;
        BaseFileOperationResponse response = new()
        {
            ErrorCode = ErrorCodeExtensions.FromHttpStatusCode(statusCode),
            ErrorMessage = ErrorMessages.ForStatusCode(statusCode) ?? string.Empty
        };

        return context.Response.WriteAsJsonAsync(response, context.RequestAborted);
    }
}
