using System.Xml;
using System.Xml.Linq;

using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Services;

/// <summary>
/// Tests how MustangValidationReportParser extracts statuses from a Mustang validation report.
/// </summary>
public class MustangValidationReportParserTests
{
    private static string Report(string overall, string? pdf, string? xml, string extra = "") =>
        $"""
        <validation>
          <pdf>{(pdf is null ? "" : $"<summary status=\"{pdf}\"/>")}</pdf>
          <xml>{(xml is null ? "" : $"<summary status=\"{xml}\"/>")}</xml>
          {extra}
          <summary status="{overall}"/>
        </validation>
        """;

    /// <summary>
    /// Verifies that the overall, PDF and XML statuses are returned when all sections are reported.
    /// </summary>
    /// <param name="pdf">The PDF status in the report.</param>
    /// <param name="overall">The overall status in the report.</param>
    /// <param name="xml">The XML status in the report.</param>
    [Theory]
    [InlineData("valid", "valid", "valid")]
    [InlineData("invalid", "valid", "invalid")]
    [InlineData("invalid", "invalid", "valid")]
    [InlineData("invalid", "invalid", "invalid")]
    public void WhenAllSectionsReportedThenStatusesAreReturned(string overall, string pdf, string xml)
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report(overall, pdf, xml));

        Assert.Equal(new MustangValidationStatuses(overall, pdf, xml, "unknown"), result);
    }

    /// <summary>
    /// Verifies that an invalid PDF section does not change a valid overall status.
    /// </summary>
    [Fact]
    public void WhenPdfInvalidButOverallValidThenPdfIsInvalidAndOverallIsValid()
    {
        // BR-FX-DE-03: PDF/A errors are warnings for German invoices.
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", "invalid", "valid"));

        Assert.Equal(new MustangValidationStatuses("valid", "invalid", "valid", "unknown"), result);
    }

    /// <summary>
    /// Verifies that a missing PDF section results in an unknown PDF status.
    /// </summary>
    [Fact]
    public void WhenPdfSectionMissingThenPdfStatusIsUnknown()
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", null, "valid"));

        Assert.Equal("unknown", result.Pdf);
    }

    /// <summary>
    /// Verifies that a missing XML section results in an unknown XML status.
    /// </summary>
    [Fact]
    public void WhenXmlSectionMissingThenXmlStatusIsUnknown()
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", "valid", null));

        Assert.Equal("unknown", result.Xml);
    }

    /// <summary>
    /// Verifies that a nested summary is not mistaken for the overall status.
    /// </summary>
    [Fact]
    public void WhenOnlyNestedSummaryExistsThenOverallStatusIsUnknown()
    {
        const string report = """<validation><pdf><nested><summary status="valid"/></nested></pdf></validation>""";

        MustangValidationStatuses result = MustangValidationReportParser.Parse(report);

        Assert.Equal("unknown", result.Overall);
    }

    /// <summary>
    /// Verifies that a null or whitespace report results in unknown statuses.
    /// </summary>
    /// <param name="report">The report text under test.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WhenReportIsNullOrWhitespaceThenAllStatusesAreUnknown(string? report)
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(report);

        Assert.Equal(MustangValidationStatuses.Unknown, result);
    }

    /// <summary>
    /// Verifies that the signature status is returned when the signature element is present.
    /// </summary>
    /// <param name="signature">The signature status in the report.</param>
    [Theory]
    [InlineData("valid")]
    [InlineData("invalid")]
    public void WhenSignatureElementPresentThenSignatureStatusIsReturned(string signature)
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", "valid", "valid", $"<signature>{signature}</signature>"));

        Assert.Equal(signature, result.Signature);
    }

    /// <summary>
    /// Verifies that whitespace around the signature status is trimmed.
    /// </summary>
    [Fact]
    public void WhenSignatureElementHasSurroundingWhitespaceThenItIsTrimmed()
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", "valid", "valid", "<signature> valid </signature>"));

        Assert.Equal("valid", result.Signature);
    }

    /// <summary>
    /// Verifies that a missing signature element results in an unknown signature status.
    /// </summary>
    [Fact]
    public void WhenSignatureElementMissingThenSignatureStatusIsUnknown()
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", "valid", "valid"));

        Assert.Equal("unknown", result.Signature);
    }

    /// <summary>
    /// Verifies that an empty signature element results in an unknown signature status.
    /// </summary>
    [Fact]
    public void WhenSignatureElementEmptyThenSignatureStatusIsUnknown()
    {
        MustangValidationStatuses result = MustangValidationReportParser.Parse(Report("valid", "valid", "valid", "<signature/>"));

        Assert.Equal("unknown", result.Signature);
    }

    /// <summary>
    /// Verifies that a malformed report throws an XmlException.
    /// </summary>
    [Fact]
    public void WhenReportIsMalformedThenXmlExceptionIsThrown() => Assert.ThrowsAny<XmlException>(() => MustangValidationReportParser.Parse("<validation>"));

    /// <summary>
    /// Verifies that the statuses are returned from a parsed report.
    /// </summary>
    [Fact]
    public void WhenParsedReportIsGivenThenStatusesAreReturned()
    {
        XDocument report = XDocument.Parse(Report("invalid", "valid", "invalid", "<signature>valid</signature>"), LoadOptions.PreserveWhitespace);

        MustangValidationStatuses result = MustangValidationReportParser.Parse(report);

        Assert.Equal(new MustangValidationStatuses("invalid", "valid", "invalid", "valid"), result);
    }

    /// <summary>
    /// Verifies that the input error is returned from a parsed report.
    /// </summary>
    [Fact]
    public void WhenParsedReportContainsInputErrorThenErrorCodeIsReturned()
    {
        XDocument report = XDocument.Parse(
            Report("invalid", null, "invalid", """<messages><exception type="8">Message</exception></messages>"""),
            LoadOptions.PreserveWhitespace);

        ErrorCode? result = MustangValidationReportParser.FindInputError(report);

        Assert.Equal(ErrorCode.InvalidFileFormat, result);
    }

    /// <summary>
    /// Verifies that a Mustang error type that shows an input problem maps to the matching error code.
    /// </summary>
    /// <param name="type">The Mustang error type in the report.</param>
    /// <param name="expected">The expected error code.</param>
    [Theory]
    [InlineData("1", ErrorCode.FileNotFound)]
    [InlineData("3", ErrorCode.XmlDataNotFound)]
    [InlineData("5", ErrorCode.InvalidFileFormat)]
    [InlineData("7", ErrorCode.IoExceptionPdf)]
    [InlineData("8", ErrorCode.InvalidFileFormat)]
    [InlineData("9", ErrorCode.IoExceptionXml)]
    [InlineData("20", ErrorCode.NotAPdf)]
    [InlineData("22", ErrorCode.GenericXmlValidationException)]
    public void WhenReportContainsInputErrorThenErrorCodeIsReturned(string type, ErrorCode expected)
    {
        ErrorCode? result = MustangValidationReportParser.FindInputError(
            Report("invalid", null, "invalid", $"""<messages><error type="{type}">Message</error></messages>"""));

        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Verifies that a Mustang exception that shows an input problem maps to the matching error code.
    /// Mustang CLI writes an exception, for example, for malformed XML (type 8) and for a PDF without embedded XML (type 17).
    /// </summary>
    /// <param name="type">The Mustang error type of the exception in the report.</param>
    /// <param name="expected">The expected error code.</param>
    [Theory]
    [InlineData("3", ErrorCode.XmlDataNotFound)]
    [InlineData("7", ErrorCode.IoExceptionPdf)]
    [InlineData("8", ErrorCode.InvalidFileFormat)]
    [InlineData("9", ErrorCode.IoExceptionXml)]
    [InlineData("17", ErrorCode.XmlDataNotFound)]
    [InlineData("22", ErrorCode.GenericXmlValidationException)]
    public void WhenReportContainsInputExceptionThenErrorCodeIsReturned(string type, ErrorCode expected)
    {
        ErrorCode? result = MustangValidationReportParser.FindInputError(
            Report("invalid", null, "invalid", $"""<messages><exception type="{type}">Message</exception></messages>"""));

        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Verifies that a Mustang exception with a content error type is not an input error.
    /// </summary>
    [Fact]
    public void WhenReportContainsContentExceptionThenNoInputErrorIsReturned()
    {
        ErrorCode? result = MustangValidationReportParser.FindInputError(
            Report("invalid", null, "invalid", """<messages><exception type="24">Message</exception></messages>"""));

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that the first input finding is returned when the report contains errors and exceptions.
    /// </summary>
    [Fact]
    public void WhenReportContainsErrorsAndExceptionsThenFirstInputFindingIsReturned()
    {
        const string messages = """<messages><error type="4">Rule</error><exception type="17">XML could not be extracted</exception><error type="20">Not a PDF</error></messages>""";

        ErrorCode? result = MustangValidationReportParser.FindInputError(Report("invalid", "valid", null, messages));

        Assert.Equal(ErrorCode.XmlDataNotFound, result);
    }

    /// <summary>
    /// Verifies that errors in the invoice content are not input errors. An error of type 17 is a context error
    /// in the content, for example XMP metadata that does not agree with the XML.
    /// </summary>
    /// <param name="type">The Mustang error type in the report, or an attribute value that is not a number.</param>
    [Theory]
    [InlineData("4")]
    [InlineData("17")]
    [InlineData("18")]
    [InlineData("24")]
    [InlineData("")]
    [InlineData("x")]
    public void WhenReportContainsOnlyContentErrorsThenNoInputErrorIsReturned(string type)
    {
        ErrorCode? result = MustangValidationReportParser.FindInputError(
            Report("invalid", null, "invalid", $"""<messages><error type="{type}">Message</error></messages>"""));

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that the first input error is returned when the report also contains content errors.
    /// </summary>
    [Fact]
    public void WhenReportContainsContentAndInputErrorsThenFirstInputErrorIsReturned()
    {
        const string messages = """<messages><error type="4">Rule</error><error type="20">Not a PDF</error><error type="3">Root</error></messages>""";

        ErrorCode? result = MustangValidationReportParser.FindInputError(Report("invalid", "invalid", null, messages));

        Assert.Equal(ErrorCode.NotAPdf, result);
    }

    /// <summary>
    /// Verifies that an empty report has no input error.
    /// </summary>
    /// <param name="report">The report text under test.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WhenReportIsNullOrWhitespaceThenNoInputErrorIsReturned(string? report)
    {
        ErrorCode? result = MustangValidationReportParser.FindInputError(report);

        Assert.Null(result);
    }

    /// <summary>
    /// Verifies that a malformed report throws an XmlException when input errors are searched.
    /// </summary>
    [Fact]
    public void WhenReportIsMalformedThenFindInputErrorThrowsXmlException() => Assert.ThrowsAny<XmlException>(() => MustangValidationReportParser.FindInputError("<validation>"));
}
