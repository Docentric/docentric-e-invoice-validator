using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Docentric.EInvoice.Validator.RestServer.Services;

/// <summary>
/// Removes server details from a Mustang CLI validation report before the API returns it to a client.
/// </summary>
/// <remarks>
/// Mustang CLI adds the Java stack trace of an exception to the message as escaped text
/// (<c>&lt;stacktrace&gt;...&lt;/stacktrace&gt;</c>). The stack trace and absolute file system paths are removed
/// from all text values and attribute values. The XML structure, the validation messages and the line breaks stay the same.
/// A report without stack traces and paths is returned without changes, so that its formatting stays the same.
/// </remarks>
public static partial class MustangReportSanitizer
{
    /// <summary>
    /// Removes Java stack traces and absolute file system paths from a Mustang CLI validation report.
    /// </summary>
    /// <param name="reportXml">The XML report written by the Mustang CLI.</param>
    /// <returns>
    /// The sanitized report, or <paramref name="reportXml"/> without changes when it is <see langword="null"/>,
    /// empty, contains only white space or contains no stack traces and paths.
    /// </returns>
    /// <exception cref="System.Xml.XmlException">Thrown when <paramref name="reportXml"/> is not well-formed XML.</exception>
    [return: NotNullIfNotNull(nameof(reportXml))]
    public static string? Sanitize(string? reportXml)
    {
        if (string.IsNullOrWhiteSpace(reportXml))
            return reportXml;

        return Sanitize(XDocument.Parse(reportXml, LoadOptions.PreserveWhitespace), reportXml);
    }

    /// <summary>
    /// Removes Java stack traces and absolute file system paths from a parsed Mustang CLI validation report.
    /// </summary>
    /// <param name="report">
    /// The parsed report. Load it with <see cref="LoadOptions.PreserveWhitespace"/>, so that the line breaks and the
    /// indentation stay the same. The method changes this document.
    /// </param>
    /// <param name="reportXml">The XML text that <paramref name="report"/> was parsed from.</param>
    /// <returns>
    /// The sanitized report, or <paramref name="reportXml"/> without changes when the report contains no stack traces and paths.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> or <paramref name="reportXml"/> is <see langword="null"/>.</exception>
    public static string Sanitize(XDocument report, string reportXml)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(reportXml);

        bool isChanged = false;

        foreach (XText text in report.DescendantNodes().OfType<XText>())
        {
            string sanitized = SanitizeValue(text.Value);
            if (sanitized == text.Value)
                continue;

            text.Value = sanitized;
            isChanged = true;
        }

        foreach (XAttribute attribute in report.Descendants().Attributes())
        {
            string sanitized = SanitizeValue(attribute.Value);
            if (sanitized == attribute.Value)
                continue;

            attribute.Value = sanitized;
            isChanged = true;
        }

        return isChanged ? Serialize(report) : reportXml;
    }

    /// <summary>
    /// Finds the Java stack traces that <see cref="Sanitize(XDocument, string)"/> removes from a parsed Mustang CLI
    /// validation report, so that the server can write them to its log.
    /// </summary>
    /// <param name="report">The parsed report. The method does not change this document.</param>
    /// <returns>
    /// The text of each stack trace without the <c>stacktrace</c> tags, in the order of <see cref="Sanitize(XDocument, string)"/>.
    /// The list is empty when the report contains no stack traces.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<string> FindStackTraces(XDocument report)
    {
        ArgumentNullException.ThrowIfNull(report);

        IEnumerable<string> values = report.DescendantNodes().OfType<XText>().Select(text => text.Value)
            .Concat(report.Descendants().Attributes().Select(attribute => attribute.Value));

        return values
            .SelectMany(value => StackTraceRegex().Matches(value))
            .Select(match => match.Groups["trace"].Value.Trim())
            .ToList();
    }

    // Writes the line breaks as they are in the parsed report. The default writer settings replace them with
    // Environment.NewLine, which makes the output different on Windows and Linux.
    private static string Serialize(XDocument document)
    {
        StringBuilder builder = new();
        if (document.Declaration is not null)
            builder.Append(document.Declaration);

        XmlWriterSettings settings = new() { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.None };
        using (XmlWriter writer = XmlWriter.Create(builder, settings))
        {
            foreach (XNode node in document.Nodes())
                node.WriteTo(writer);
        }

        return builder.ToString();
    }

    private static string SanitizeValue(string value)
    {
        string result = StackTraceRegex().Replace(value, string.Empty);
        return MustangDiagnosticsSanitizer.ReplaceFilePaths(result, includeUnixPaths: false);
    }

    // The stack trace that Mustang CLI adds to a message. A stack trace without an end tag continues to the end of the value.
    [GeneratedRegex(@"\s*<stacktrace>(?<trace>.*?)(?:</stacktrace>|$)", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex StackTraceRegex();
}
