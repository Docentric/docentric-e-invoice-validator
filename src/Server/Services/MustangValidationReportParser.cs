using System.Globalization;
using System.Xml.Linq;

using Docentric.EInvoice.Validator.RestServer.Contracts;

namespace Docentric.EInvoice.Validator.RestServer.Services;

/// <summary>
/// Overall and per-section statuses extracted from a Mustang CLI validation report.
/// Each status is the raw <c>status</c> attribute value (e.g. "valid", "invalid") or "unknown" when not reported.
/// </summary>
/// <param name="Overall">Status of the top-level summary.</param>
/// <param name="Pdf">Status of the PDF section summary.</param>
/// <param name="Xml">Status of the embedded XML section summary.</param>
/// <param name="Signature">Value of the <c>signature</c> element (e.g. "valid", "invalid").</param>
public sealed record MustangValidationStatuses(string Overall, string Pdf, string Xml, string Signature)
{
    /// <summary>Statuses used when the report is missing or cannot be interpreted.</summary>
    public static MustangValidationStatuses Unknown { get; } = new(UnknownStatus, UnknownStatus, UnknownStatus, UnknownStatus);

    internal const string UnknownStatus = "unknown";
}

/// <summary>
/// Parses the XML validation report produced by the Mustang CLI.
/// </summary>
public static class MustangValidationReportParser
{
    /// <summary>
    /// Extracts the overall, PDF and XML statuses from the report.
    /// </summary>
    /// <param name="reportXml">The XML report written by the Mustang CLI.</param>
    /// <returns>The parsed statuses; sections missing from the report are "unknown".</returns>
    /// <exception cref="System.Xml.XmlException">Thrown when <paramref name="reportXml"/> is not well-formed XML.</exception>
    public static MustangValidationStatuses Parse(string? reportXml)
    {
        if (string.IsNullOrWhiteSpace(reportXml))
            return MustangValidationStatuses.Unknown;

        XElement? root = XDocument.Parse(reportXml).Root;

        // Use direct child Elements() instead of Descendants() to target the top-level <summary status="..."/>
        // which represents the overall validation result aggregating both <pdf> and <xml> sub-results.
        // See: https://www.mustangproject.org/commandline/#validate
        // Under ZuGFeRD rule BR-FX-DE-03, PDF/A failures are warnings (not fatal) for German invoices,
        // so the overall status may be "valid" even when the PDF section reports "invalid".
        return new MustangValidationStatuses(
            GetSummaryStatus(root),
            GetSummaryStatus(root?.Element("pdf")),
            GetSummaryStatus(root?.Element("xml")),
            GetSignatureStatus(root));
    }

    /// <summary>
    /// Finds the first error in the report that shows that the input file cannot be validated as an e-invoice
    /// (for example a missing file, an unknown root element or a file that is not a PDF).
    /// </summary>
    /// <param name="reportXml">The XML report written by the Mustang CLI.</param>
    /// <returns>
    /// The error code of the first input error, or <see langword="null"/> when the report has no input error.
    /// Errors in the invoice content (for example schematron rules) are not input errors.
    /// </returns>
    /// <exception cref="System.Xml.XmlException">Thrown when <paramref name="reportXml"/> is not well-formed XML.</exception>
    public static ErrorCode? FindInputError(string? reportXml)
    {
        if (string.IsNullOrWhiteSpace(reportXml))
            return null;

        // Mustang CLI writes its error types only as <error type="N"> in the report, never as exit codes.
        // See: https://www.mustangproject.org/commandline/#validate
        return XDocument.Parse(reportXml)
            .Descendants("error")
            .Select(error => int.TryParse(error.Attribute("type")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int type)
                ? MapInputErrorType(type)
                : null)
            .FirstOrDefault(errorCode => errorCode is not null);
    }

    private static ErrorCode? MapInputErrorType(int type) => type switch
    {
        1 => ErrorCode.FileNotFound,
        3 => ErrorCode.XmlDataNotFound,
        // Type 5 ("File too small") is reported for well-formed XML that is not an e-invoice.
        5 => ErrorCode.InvalidFileFormat,
        7 => ErrorCode.IoExceptionPdf,
        8 => ErrorCode.InvalidFileFormat,
        9 => ErrorCode.IoExceptionXml,
        20 => ErrorCode.NotAPdf,
        _ => null
    };

    // The signature element's location in the report is not fixed, so search all descendants.
    private static string GetSignatureStatus(XElement? root)
    {
        string? value = root?.Descendants("signature").FirstOrDefault()?.Value.Trim();
        return string.IsNullOrEmpty(value) ? MustangValidationStatuses.UnknownStatus : value;
    }

    private static string GetSummaryStatus(XElement? parent) =>
        parent?.Elements("summary").FirstOrDefault()?.Attribute("status")?.Value ?? MustangValidationStatuses.UnknownStatus;
}
