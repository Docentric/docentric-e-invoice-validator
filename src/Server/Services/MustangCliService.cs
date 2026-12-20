using System.ComponentModel;
using System.Diagnostics;

using Docentric.EInvoice.Validator.RestServer.Configuration;

using Microsoft.Extensions.Options;

namespace Docentric.EInvoice.Validator.RestServer.Services;

/// <summary>
/// Provides methods for executing Mustang CLI commands to validate and extract ZuGFeRD/Factur-X data.
/// </summary>
/// <param name="logger">The logger instance for logging information and errors.</param>
/// <param name="options">The settings for the Java process, for example the maximum heap size.</param>
public sealed class MustangCliService(ILogger<MustangCliService> logger, IOptions<MustangCliOptions> options)
{
    /// <summary>
    /// The output language used when none is specified.
    /// </summary>
    public const string DefaultLanguage = "en";

    /// <summary>
    /// The output languages supported by Mustang CLI.
    /// </summary>
    public static readonly IReadOnlySet<string> SupportedLanguages = new HashSet<string>(["en", "fr", "de"], StringComparer.OrdinalIgnoreCase);

    private const string JavaMaxHeapSizeOption = "-Xmx";
    private const string FileEncoding = "-Dfile.encoding=UTF-8";

    // Short-lived CLI process: fast startup matters more than peak throughput.
    private const string JavaFastStartup = "-XX:TieredStopAtLevel=1";
    private const string JavaSerialGc = "-XX:+UseSerialGC";

    /// <summary>
    /// Validates a ZuGFeRD/Factur-X PDF file.
    /// </summary>
    /// <param name="sourceFilePath">The path to the PDF file to validate.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>A <see cref="MustangCliResult"/> containing validation results.</returns>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled. The Java process is stopped first.</exception>
    public Task<MustangCliResult> ValidateAsync(string sourceFilePath, CancellationToken cancellationToken)
        => ExecuteAsync("validate", ["--source", sourceFilePath], cancellationToken);

    /// <summary>
    /// Extracts embedded XML from a ZuGFeRD/Factur-X PDF file.
    /// </summary>
    /// <param name="sourceFilePath">The path to the PDF file.</param>
    /// <param name="outputFilePath">The path where the extracted XML should be saved.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>A <see cref="MustangCliResult"/> containing extraction results.</returns>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled. The Java process is stopped first.</exception>
    public Task<MustangCliResult> ExtractXmlAsync(string sourceFilePath, string outputFilePath, CancellationToken cancellationToken)
        => ExecuteAsync("extract", ["--source", sourceFilePath, "--out", outputFilePath], cancellationToken);

    /// <summary>
    /// Converts Factur-X or UBL XML file to a PDF document.
    /// </summary>
    /// <param name="sourceFilePath">The path to the XML file.</param>
    /// <param name="outputFilePath">The path where the generated PDF should be saved.</param>
    /// <param name="language">The output language (en, fr or de). Falls back to <see cref="DefaultLanguage"/> when null or empty.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>A <see cref="MustangCliResult"/> containing conversion results.</returns>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled. The Java process is stopped first.</exception>
    /// <remarks>
    /// The language is always passed explicitly, because Mustang CLI otherwise prompts for it on stdin and blocks.
    /// </remarks>
    public Task<MustangCliResult> ConvertXmlToPdfAsync(string sourceFilePath, string outputFilePath, string? language, CancellationToken cancellationToken)
        => ExecuteAsync("pdf", ["--source", sourceFilePath, "--out", outputFilePath, "--language", string.IsNullOrWhiteSpace(language) ? DefaultLanguage : language], cancellationToken);


    /// <summary>
    /// Gets the version of the Mustang CLI jar file deployed next to the application.
    /// </summary>
    /// <returns>The version read from the embedded Maven <c>pom.properties</c> of the jar, or <see langword="null"/> when the jar file is not found, cannot be read or does not contain a valid version.</returns>
    public string? GetMustangCliVersion()
        => MustangJarLocator.ReadVersion(AppContext.BaseDirectory);

    /// <summary>
    /// Checks if Mustang CLI is available by executing the help command.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>True if Mustang CLI executed successfully, false otherwise.</returns>
    public async Task<bool> CheckAvailabilityAsync(CancellationToken cancellationToken)
    {
        try
        {
            MustangCliResult result = await ExecuteAsync("help", [], cancellationToken);
            return result.IsSuccess;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Executes a Mustang CLI command with the specified action and arguments.
    /// </summary>
    /// <param name="action">The Mustang CLI action to perform (e.g., "validate", "extract", "help").</param>
    /// <param name="additionalArguments">Additional command-line arguments to pass to Mustang CLI.</param>
    /// <param name="cancellationToken">The cancellation token for managing task cancellation.</param>
    /// <returns>A <see cref="MustangCliResult"/> containing the exit code, stdout, and stderr.</returns>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled. The Java process is stopped first.</exception>
    private async Task<MustangCliResult> ExecuteAsync(string action, string[] additionalArguments, CancellationToken cancellationToken)
    {
        string? mustangJarFile = MustangJarLocator.FindJarFileName(AppContext.BaseDirectory);

        if (mustangJarFile is null)
        {
            logger.LogError("Mustang CLI jar file was not found (action: {Action}).", action);
            return MustangCliResult.Failed($"Mustang CLI jar file was not found (action: {action}).");
        }

        ProcessStartInfo processStartInfo = new()
        {
            FileName = JavaLocator.GetExecutable(),
            ArgumentList = { JavaMaxHeapSizeOption + options.Value.JavaMaxHeapSize, JavaFastStartup, JavaSerialGc, FileEncoding, "-jar", mustangJarFile },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = AppContext.BaseDirectory
        };

        // Add common Mustang CLI flags
        processStartInfo.ArgumentList.Add("--no-notices");
        processStartInfo.ArgumentList.Add("--disable-file-logging");

        // Add action
        processStartInfo.ArgumentList.Add("--action");
        processStartInfo.ArgumentList.Add(action);

        // Add additional arguments
        foreach (string arg in additionalArguments)
        {
            processStartInfo.ArgumentList.Add(arg);
        }

        Process? process;
        try
        {
            process = Process.Start(processStartInfo);
        }
        catch (Win32Exception ex)
        {
            // Thrown when the Java executable does not exist or cannot be run.
            logger.LogError(ex, "Failed to start the Java process for Mustang CLI (action: {Action}).", action);
            return MustangCliResult.Failed($"Failed to start Java process with Mustang CLI (action: {action}).");
        }

        using (process)
        {
            if (process == null)
            {
                logger.LogError("The Java process for Mustang CLI did not start (action: {Action}).", action);
                return MustangCliResult.Failed($"Failed to start Java process with Mustang CLI (action: {action}).");
            }

            // Read both streams concurrently to avoid deadlock
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);

            try
            {
                // Wait for both reads to complete
                await Task.WhenAll(stdoutTask, stderrTask);
                string stdout = await stdoutTask;
                string stderr = await stderrTask;

                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode != 0)
                {
                    // Mustang CLI also exits with -1 when the validation finds errors in the invoice, so this is a normal
                    // result. The standard error output can be long, so it is written only at Debug level.
                    logger.LogInformation("Mustang CLI action {Action} finished with exit code {ExitCode} and {StandardErrorLength} characters of standard error output.", action, process.ExitCode, stderr.Length);
                    logger.LogDebug("Standard error output of Mustang CLI action {Action}: {StandardError}", action, stderr);
                }

                return new MustangCliResult
                {
                    ExitCode = process.ExitCode,
                    StandardOutput = stdout,
                    StandardError = stderr
                };
            }
            catch (OperationCanceledException)
            {
                // Cancellation is expected when a request times out, the client disconnects or the application stops.
                logger.LogInformation("Mustang CLI action {Action} was canceled.", action);
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);

                throw;
            }
        }
    }
}
