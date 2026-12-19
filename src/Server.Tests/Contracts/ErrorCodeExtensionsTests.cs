using Docentric.EInvoice.Validator.RestServer.Contracts;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Contracts;

/// <summary>
/// Tests the mappings between <see cref="ErrorCode"/> values and HTTP status codes.
/// </summary>
public class ErrorCodeExtensionsTests
{
    /// <summary>
    /// Verifies that each error code maps to the HTTP status code that the API returns with it.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="expectedStatusCode">The expected HTTP status code.</param>
    [Theory]
    [InlineData(ErrorCode.Success, 200)]
    [InlineData(ErrorCode.ExecutionError, 400)]
    [InlineData(ErrorCode.FileNotFound, 400)]
    [InlineData(ErrorCode.XmlDataNotFound, 400)]
    [InlineData(ErrorCode.InvalidFileFormat, 400)]
    [InlineData(ErrorCode.XRechnungSchematronValidationFailed, 400)]
    [InlineData(ErrorCode.InvalidRequest, 400)]
    [InlineData(ErrorCode.ProcessingTimeout, 408)]
    [InlineData(ErrorCode.UnknownError, 500)]
    [InlineData(ErrorCode.InternalServerError, 500)]
    public void WhenErrorCodeIsMappedThenToHttpStatusCodeReturnsExpectedStatus(ErrorCode errorCode, int expectedStatusCode)
    {
        int statusCode = errorCode.ToHttpStatusCode();

        Assert.Equal(expectedStatusCode, statusCode);
    }

    /// <summary>
    /// Verifies that an HTTP error status code without an API handler maps to the expected error code.
    /// </summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="expectedErrorCode">The expected error code.</param>
    [Theory]
    [InlineData(400, ErrorCode.InvalidRequest)]
    [InlineData(404, ErrorCode.InvalidRequest)]
    [InlineData(405, ErrorCode.InvalidRequest)]
    [InlineData(408, ErrorCode.ProcessingTimeout)]
    [InlineData(413, ErrorCode.InvalidRequest)]
    [InlineData(415, ErrorCode.InvalidRequest)]
    [InlineData(500, ErrorCode.InternalServerError)]
    [InlineData(503, ErrorCode.InternalServerError)]
    public void WhenStatusCodeIsMappedThenFromHttpStatusCodeReturnsExpectedErrorCode(int statusCode, ErrorCode expectedErrorCode)
    {
        ErrorCode errorCode = ErrorCodeExtensions.FromHttpStatusCode(statusCode);

        Assert.Equal(expectedErrorCode, errorCode);
    }
}
