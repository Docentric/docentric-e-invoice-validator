using Docentric.EInvoice.Validator.RestServer.Contracts;

namespace Docentric.EInvoice.Validator.RestServer.Services;

/// <summary>
/// Represents the result of a Mustang CLI command execution.
/// </summary>
public sealed class MustangCliResult
{
    // Mustang CLI calls System.exit(-1) for all failures. Windows reports -1, Linux and macOS report 255.
    private const int MustangFailureExitCode = -1;
    private const int MustangFailureExitCodeUnix = 255;

    /// <summary>
    /// The exit code returned by the Mustang CLI process.
    /// </summary>
    public int ExitCode { get; init; }

    /// <summary>
    /// The standard output from the Mustang CLI process.
    /// </summary>
    public string StandardOutput { get; init; } = string.Empty;

    /// <summary>
    /// The standard error from the Mustang CLI process.
    /// </summary>
    public string StandardError { get; init; } = string.Empty;

    /// <summary>
    /// Indicates whether the command executed successfully (exit code 0).
    /// </summary>
    public bool IsSuccess => ExitCode == 0;

    /// <summary>
    /// Error message if the process failed to start.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Indicates whether the process failed to start.
    /// </summary>
    public bool ProcessStartFailed => ErrorMessage != null;

    /// <summary>
    /// Gets the error code that describes the process result.
    /// </summary>
    /// <remarks>
    /// Mustang CLI does not use its validation error types (1-27) as exit codes. These types are only in the validation report.
    /// </remarks>
    /// <value>
    /// <see cref="Contracts.ErrorCode.InternalServerError"/> when the process did not start, <see cref="Contracts.ErrorCode.Success"/> for exit code 0,
    /// <see cref="Contracts.ErrorCode.ExecutionError"/> for the Mustang CLI failure exit code (-1, or 255 on Linux and macOS),
    /// and <see cref="Contracts.ErrorCode.UnknownError"/> for all other exit codes.
    /// </value>
    public ErrorCode ErrorCode => this switch
    {
        { ProcessStartFailed: true } => ErrorCode.InternalServerError,
        { ExitCode: 0 } => ErrorCode.Success,
        { ExitCode: MustangFailureExitCode or MustangFailureExitCodeUnix } => ErrorCode.ExecutionError,
        _ => ErrorCode.UnknownError,
    };

    /// <summary>
    /// Creates a failed result when the process couldn't be started.
    /// </summary>
    internal static MustangCliResult Failed(string errorMessage) => new()
    {
        ExitCode = -1,
        ErrorMessage = errorMessage
    };
}
