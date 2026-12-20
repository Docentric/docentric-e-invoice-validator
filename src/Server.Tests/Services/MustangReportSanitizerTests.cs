using System.Xml;
using System.Xml.Linq;

using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Services;

/// <summary>
/// Tests the removal of server details from a Mustang CLI validation report.
/// </summary>
public class MustangReportSanitizerTests
{
    private const string ExceptionMessage = "Cannot invoke \"String.contains(java.lang.CharSequence)\" because \"contextProfile\" is null";

    // The report that Mustang CLI 2.27.0 writes for a UBL invoice without a CustomizationID.
    // The stack trace is escaped text in the value of the exception element.
    private const string ReportWithStackTrace = """
        <?xml version="1.0" encoding="UTF-8"?>

        <validation filename="in.xml" datetime="2026-12-20 11:40:38">
          <xml>
            <messages>
              <exception type="22">Cannot invoke "String.contains(java.lang.CharSequence)" because "contextProfile" is null&lt;stacktrace&gt;java.lang.NullPointerException: Cannot invoke &amp;quot;String.contains(java.lang.CharSequence)&amp;quot; because &amp;quot;contextProfile&amp;quot; is null at org.mustangproject.validator.XMLValidator.validate(XMLValidator.java:333) at org.mustangproject.commandline.Main.main(Main.java:493) &lt;/stacktrace&gt;</exception>
            </messages>
            <summary status="invalid"/>
          </xml>
          <messages></messages>
          <summary status="invalid"/>
        </validation>
        """;

    // A notice location is an XPath expression that looks like an absolute Unix path.
    private const string NoticeLocation = "/*:CrossIndustryInvoice[namespace-uri()='urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100'][1]";

    private const string ReportWithoutServerDetails = $"""
        <validation filename="in.xml">
          <xml>
            <messages>
              <notice type="27" location="{NoticeLocation}" criterion="ram:BuyerReference">[BR-DE-15] Das Element "Buyer reference" (BT-10) muss übermittelt werden.</notice>
            </messages>
            <summary status="valid"/>
          </xml>
          <summary status="valid"/>
        </validation>
        """;

    /// <summary>
    /// Verifies that the escaped stack trace is removed from the exception message.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTraceThenStackTraceIsRemoved()
    {
        string? sanitized = MustangReportSanitizer.Sanitize(ReportWithStackTrace);

        Assert.DoesNotContain("stacktrace", sanitized, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies that the Java stack frames of the stack trace are removed.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTraceThenStackFramesAreRemoved()
    {
        string? sanitized = MustangReportSanitizer.Sanitize(ReportWithStackTrace);

        Assert.DoesNotContain("at org.mustangproject", sanitized, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the exception message before the stack trace is kept.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTraceThenExceptionMessageIsKept()
    {
        string? sanitized = MustangReportSanitizer.Sanitize(ReportWithStackTrace);

        Assert.Equal(ExceptionMessage, XDocument.Parse(sanitized).Descendants("exception").Single().Value);
    }

    /// <summary>
    /// Verifies that removing the stack trace keeps the elements of the report.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTraceThenElementsAreKept()
    {
        string? sanitized = MustangReportSanitizer.Sanitize(ReportWithStackTrace);

        Assert.Equal(
            ["validation", "xml", "messages", "exception", "summary", "messages", "summary"],
            XDocument.Parse(sanitized).Descendants().Select(element => element.Name.LocalName));
    }

    /// <summary>
    /// Verifies that removing the stack trace keeps the XML declaration, the line breaks and the other text of the report.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTraceThenOnlyStackTraceIsRemoved()
    {
        const string report = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n\n<validation>\n  <exception type=\"22\">Message&lt;stacktrace&gt;java.lang.NullPointerException at org.mustangproject.Main.main(Main.java:1)&lt;/stacktrace&gt;</exception>\n</validation>";

        string? sanitized = MustangReportSanitizer.Sanitize(report);

        Assert.Equal("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n\n<validation>\n  <exception type=\"22\">Message</exception>\n</validation>", sanitized);
    }

    /// <summary>
    /// Verifies that the path of the temporary upload file in the PDF section is replaced with a placeholder.
    /// </summary>
    [Fact]
    public void WhenReportContainsTemporaryPathThenPathIsReplaced()
    {
        string path = Path.Combine(Path.GetTempPath(), "tmp1A2B.pdf");
        string report = $"<validation><pdf><report><jobs><job><item><name>{path}</name></item></job></jobs></report></pdf></validation>";

        string? sanitized = MustangReportSanitizer.Sanitize(report);

        Assert.Equal(MustangDiagnosticsSanitizer.PathPlaceholder, XDocument.Parse(sanitized).Descendants("name").Single().Value);
    }

    /// <summary>
    /// Verifies that a quoted file URL with a space in a report message is fully replaced with a placeholder.
    /// </summary>
    [Fact]
    public void WhenReportContainsQuotedFileUrlWithSpaceThenUrlIsReplaced()
    {
        const string report = "<validation><messages><exception type=\"9\">Cannot read \"file:/C:/Program Files/Java/conf/security/java.security\"</exception></messages></validation>";

        string? sanitized = MustangReportSanitizer.Sanitize(report);

        Assert.Equal("Cannot read \"<file>\"", XDocument.Parse(sanitized).Descendants("exception").Single().Value);
    }

    /// <summary>
    /// Verifies that a report without stack traces and paths is returned without changes, including XPath locations and formatting.
    /// </summary>
    [Fact]
    public void WhenReportHasNoServerDetailsThenReportIsNotChanged()
    {
        string? sanitized = MustangReportSanitizer.Sanitize(ReportWithoutServerDetails);

        Assert.Equal(ReportWithoutServerDetails, sanitized);
    }

    /// <summary>
    /// Verifies that an empty report is returned without changes.
    /// </summary>
    /// <param name="report">The empty report.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WhenReportIsNullOrWhitespaceThenReportIsReturned(string? report)
    {
        string? sanitized = MustangReportSanitizer.Sanitize(report);

        Assert.Equal(report, sanitized);
    }

    /// <summary>
    /// Verifies that a malformed report throws an XmlException.
    /// </summary>
    [Fact]
    public void WhenReportIsMalformedThenXmlExceptionIsThrown() => Assert.ThrowsAny<XmlException>(() => MustangReportSanitizer.Sanitize("<validation>"));

    /// <summary>
    /// Verifies that the stack trace is removed from a parsed report.
    /// </summary>
    [Fact]
    public void WhenParsedReportContainsStackTraceThenStackTraceIsRemoved()
    {
        XDocument report = XDocument.Parse(ReportWithStackTrace, LoadOptions.PreserveWhitespace);

        string sanitized = MustangReportSanitizer.Sanitize(report, ReportWithStackTrace);

        Assert.DoesNotContain("stacktrace", sanitized, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies that the original report text is returned when a parsed report has no stack traces and paths.
    /// </summary>
    [Fact]
    public void WhenParsedReportHasNoServerDetailsThenReportTextIsReturned()
    {
        XDocument report = XDocument.Parse(ReportWithoutServerDetails, LoadOptions.PreserveWhitespace);

        string sanitized = MustangReportSanitizer.Sanitize(report, ReportWithoutServerDetails);

        Assert.Same(ReportWithoutServerDetails, sanitized);
    }

    /// <summary>
    /// Verifies that the text of a stack trace is returned without the stacktrace tags.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTraceThenFindStackTracesReturnsStackTraceText()
    {
        XDocument report = XDocument.Parse(ReportWithStackTrace, LoadOptions.PreserveWhitespace);

        IReadOnlyList<string> stackTraces = MustangReportSanitizer.FindStackTraces(report);

        Assert.Equal(
            ["java.lang.NullPointerException: Cannot invoke &quot;String.contains(java.lang.CharSequence)&quot; because &quot;contextProfile&quot; is null at org.mustangproject.validator.XMLValidator.validate(XMLValidator.java:333) at org.mustangproject.commandline.Main.main(Main.java:493)"],
            stackTraces);
    }

    /// <summary>
    /// Verifies that stack traces in text values and attribute values are returned, text values first.
    /// </summary>
    [Fact]
    public void WhenReportContainsStackTracesInTextAndAttributeThenFindStackTracesReturnsBoth()
    {
        XDocument report = XDocument.Parse("""<v a="x&lt;stacktrace&gt;A&lt;/stacktrace&gt;"><m>y&lt;stacktrace&gt;B&lt;/stacktrace&gt;</m></v>""");

        IReadOnlyList<string> stackTraces = MustangReportSanitizer.FindStackTraces(report);

        Assert.Equal(["B", "A"], stackTraces);
    }

    /// <summary>
    /// Verifies that a stack trace without an end tag is returned up to the end of the value.
    /// </summary>
    [Fact]
    public void WhenStackTraceHasNoEndTagThenFindStackTracesReturnsTextToEndOfValue()
    {
        XDocument report = XDocument.Parse("<m>y&lt;stacktrace&gt;C at x</m>");

        IReadOnlyList<string> stackTraces = MustangReportSanitizer.FindStackTraces(report);

        Assert.Equal(["C at x"], stackTraces);
    }

    /// <summary>
    /// Verifies that no stack traces are returned for a report without stack traces.
    /// </summary>
    [Fact]
    public void WhenReportHasNoStackTraceThenFindStackTracesReturnsEmptyList()
    {
        XDocument report = XDocument.Parse(ReportWithoutServerDetails, LoadOptions.PreserveWhitespace);

        IReadOnlyList<string> stackTraces = MustangReportSanitizer.FindStackTraces(report);

        Assert.Empty(stackTraces);
    }

    /// <summary>
    /// Verifies that finding the stack traces does not change the report, so that it can run before the sanitizer.
    /// </summary>
    [Fact]
    public void WhenStackTracesAreFoundThenReportIsNotChanged()
    {
        XDocument report = XDocument.Parse(ReportWithStackTrace, LoadOptions.PreserveWhitespace);
        string before = report.ToString(SaveOptions.DisableFormatting);

        MustangReportSanitizer.FindStackTraces(report);

        Assert.Equal(before, report.ToString(SaveOptions.DisableFormatting));
    }
}
