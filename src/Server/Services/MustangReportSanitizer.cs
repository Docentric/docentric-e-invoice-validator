using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Docentric.EInvoice.Validator.RestServer.Services;

/// <summary>
/// Removes server details from a Mustang CLI validation report before the API returns it to a client.
/// </summary>
/// <remarks>
/// Mustang CLI adds the Java stack trace of an exception to the message as escaped text
/// (<c>&lt;stacktrace&gt;...&lt;/stacktrace&gt;</c>). The stack trace and absolute file system paths are removed
/// from all text values and attribute values. The XML structure and the validation messages stay the same.
/// </remarks>
public static partial class MustangReportSanitizer
{
    /// <summary>
    /// Removes Java stack traces and absolute file system paths from a Mustang CLI validation report.
    /// </summary>
    /// <param name="reportXml">The XML report written by the Mustang CLI.</param>
    /// <returns>
    /// The sanitized report, or <paramref name="reportXml"/> without changes when it is <see langword="null"/>,
    /// empty or contains only white space.
    /// </returns>
    /// <exception cref="System.Xml.XmlException">Thrown when <paramref name="reportXml"/> is not well-formed XML.</exception>
    [return: NotNullIfNotNull(nameof(reportXml))]
    public static string? Sanitize(string? reportXml)
    {
        if (string.IsNullOrWhiteSpace(reportXml))
            return reportXml;

        XDocument document = XDocument.Parse(reportXml, LoadOptions.PreserveWhitespace);

        foreach (XText text in document.DescendantNodes().OfType<XText>().ToList())
            text.Value = SanitizeValue(text.Value);

        foreach (XAttribute attribute in document.Descendants().Attributes().ToList())
            attribute.Value = SanitizeValue(attribute.Value);

        StringBuilder builder = new();
        if (document.Declaration is not null)
            builder.Append(document.Declaration).Append('\n');

        foreach (XNode node in document.Nodes())
            builder.Append(node.ToString(SaveOptions.DisableFormatting));

        return builder.ToString();
    }

    private static string SanitizeValue(string value)
    {
        string result = StackTraceRegex().Replace(value, string.Empty);
        return MustangDiagnosticsSanitizer.ReplaceFilePaths(result, includeUnixPaths: false);
    }

    // The stack trace that Mustang CLI adds to a message. A stack trace without an end tag continues to the end of the value.
    [GeneratedRegex(@"\s*<stacktrace>.*?(</stacktrace>|$)", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex StackTraceRegex();
}
