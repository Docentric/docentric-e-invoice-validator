using System.Xml.Linq;

using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Endpoints;

/// <summary>
/// Reads a Mustang CLI validation report for the validate endpoints.
/// </summary>
internal static class ValidationReportReader
{
    /// <summary>
    /// Parses the report one time, reads the statuses and the input error, writes the Java stack traces to the log
    /// and removes the server details from the report.
    /// </summary>
    /// <param name="reportXml">The XML report written by the Mustang CLI.</param>
    /// <param name="logger">The logger of the endpoint that received the file.</param>
    /// <returns>The statuses, the input error and the sanitized report.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="reportXml"/> or <paramref name="logger"/> is <see langword="null"/>.</exception>
    /// <exception cref="System.Xml.XmlException">Thrown when <paramref name="reportXml"/> is not well-formed XML.</exception>
    public static ValidationReport Read(string reportXml, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(reportXml);
        ArgumentNullException.ThrowIfNull(logger);

        XDocument document = XDocument.Parse(reportXml, LoadOptions.PreserveWhitespace);
        MustangValidationStatuses statuses = MustangValidationReportParser.Parse(document);
        ErrorCode? inputError = MustangValidationReportParser.FindInputError(document);
        LogStackTraces(document, logger);

        // Sanitize changes the document, so it must run after the other values are read.
        string sanitizedReport = MustangReportSanitizer.Sanitize(document, reportXml);

        return new ValidationReport(statuses, inputError, sanitizedReport);
    }

    // The response does not contain the stack traces, so the log is the only place where they are kept. A stack trace
    // can contain a value from the invoice, so the text is written only at Debug level, as the standard error output is.
    private static void LogStackTraces(XDocument document, ILogger logger)
    {
        IReadOnlyList<string> stackTraces = MustangReportSanitizer.FindStackTraces(document);
        if (stackTraces.Count == 0)
            return;

        logger.LogInformation("The Mustang CLI validation report contained {StackTraceCount} Java stack traces. The server removed them from the response.", stackTraces.Count);
        foreach (string stackTrace in stackTraces)
            logger.LogDebug("Java stack trace removed from the Mustang CLI validation report: {StackTrace}", stackTrace);
    }
}
