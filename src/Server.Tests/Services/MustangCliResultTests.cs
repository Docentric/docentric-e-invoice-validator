using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Services;

/// <summary>
/// Tests the mapping of Mustang CLI process results to error codes.
/// </summary>
public class MustangCliResultTests
{
    /// <summary>
    /// Verifies that the exit code of a Mustang CLI process maps to the expected error code.
    /// Mustang CLI exits with -1 for all failures, which Linux and macOS report as 255.
    /// </summary>
    /// <param name="exitCode">The process exit code.</param>
    /// <param name="expectedErrorCode">The expected error code.</param>
    [Theory]
    [InlineData(0, ErrorCode.Success)]
    [InlineData(-1, ErrorCode.ExecutionError)]
    [InlineData(255, ErrorCode.ExecutionError)]
    [InlineData(1, ErrorCode.UnknownError)]
    [InlineData(2, ErrorCode.UnknownError)]
    [InlineData(1002, ErrorCode.UnknownError)]
    public void WhenProcessExitsThenErrorCodeMatchesExitCode(int exitCode, ErrorCode expectedErrorCode)
    {
        MustangCliResult result = new() { ExitCode = exitCode };

        Assert.Equal(expectedErrorCode, result.ErrorCode);
    }

    /// <summary>
    /// Verifies that a process that did not start maps to the InternalServerError error code.
    /// </summary>
    [Fact]
    public void WhenProcessDidNotStartThenErrorCodeIsInternalServerError()
    {
        MustangCliResult result = new() { ExitCode = -1, ErrorMessage = "Java was not found." };

        Assert.Equal(ErrorCode.InternalServerError, result.ErrorCode);
    }
}
