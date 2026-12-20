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
    private static readonly XName ErrorElement = "error";
    private static readonly XName ExceptionElement = "exception";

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

        return Parse(XDocument.Parse(reportXml));
    }

    /// <summary>
    /// Extracts the overall, PDF and XML statuses from a parsed report.
    /// </summary>
    /// <param name="report">The parsed XML report written by the Mustang CLI.</param>
    /// <returns>The parsed statuses; sections missing from the report are "unknown".</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is <see langword="null"/>.</exception>
    public static MustangValidationStatuses Parse(XDocument report)
    {
        ArgumentNullException.ThrowIfNull(report);

        XElement? root = report.Root;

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
    /// Finds the first <c>error</c> or <c>exception</c> element in the report that shows that the input file
    /// cannot be validated as an e-invoice (for example a missing file, an unknown root element, a PDF without
    /// embedded XML or an XML file that Mustang CLI cannot process).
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

        return FindInputError(XDocument.Parse(reportXml));
    }

    /// <summary>
    /// Finds the first <c>error</c> or <c>exception</c> element in a parsed report that shows that the input file
    /// cannot be validated as an e-invoice.
    /// </summary>
    /// <param name="report">The parsed XML report written by the Mustang CLI.</param>
    /// <returns>
    /// The error code of the first input error, or <see langword="null"/> when the report has no input error.
    /// Errors in the invoice content (for example schematron rules) are not input errors.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is <see langword="null"/>.</exception>
    public static ErrorCode? FindInputError(XDocument report)
    {
        ArgumentNullException.ThrowIfNull(report);

        // Mustang CLI writes its error types only as <error type="N"> or <exception type="N"> in the report,
        // never as exit codes. The severity of a finding sets the element name.
        // See: https://www.mustangproject.org/commandline/#validate
        return report
            .Descendants()
            .Where(finding => finding.Name == ErrorElement || finding.Name == ExceptionElement)
            .Select(MapInputError)
            .FirstOrDefault(errorCode => errorCode is not null);
    }

    private static ErrorCode? MapInputError(XElement finding)
    {
        if (!int.TryParse(finding.Attribute("type")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int type))
            return null;

        return type switch
        {
            1 => ErrorCode.FileNotFound,
            3 => ErrorCode.XmlDataNotFound,
            // Type 5 ("File too small") is reported for well-formed XML that is not an e-invoice.
            5 => ErrorCode.InvalidFileFormat,
            7 => ErrorCode.IoExceptionPdf,
            8 => ErrorCode.InvalidFileFormat,
            9 => ErrorCode.IoExceptionXml,
            // Type 17 is a context error. As an error it is a content finding (for example XMP metadata that does
            // not agree with the XML). As an exception it means that the PDF has no embedded XML, so it agrees
            // with the result of the extract endpoint.
            17 when finding.Name == ExceptionElement => ErrorCode.XmlDataNotFound,
            20 => ErrorCode.NotAPdf,
            // Type 22 means that the XML validation stopped with an exception, so the validation is not complete.
            22 => ErrorCode.GenericXmlValidationException,
            _ => null
        };
    }

    // The signature element's location in the report is not fixed, so search all descendants.
    private static string GetSignatureStatus(XElement? root)
    {
        string? value = root?.Descendants("signature").FirstOrDefault()?.Value.Trim();
        return string.IsNullOrEmpty(value) ? MustangValidationStatuses.UnknownStatus : value;
    }

    private static string GetSummaryStatus(XElement? parent) =>
        parent?.Elements("summary").FirstOrDefault()?.Attribute("status")?.Value ?? MustangValidationStatuses.UnknownStatus;
}
