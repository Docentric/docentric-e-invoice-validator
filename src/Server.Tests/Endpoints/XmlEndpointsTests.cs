using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Endpoints;
using Docentric.EInvoice.Validator.RestServer.Tests.Services;

using Microsoft.Extensions.Logging;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Tests the XML endpoints of the REST server. Tests that need Mustang CLI are skipped when Java is not installed.
/// </summary>
/// <param name="factory">The in-memory server factory shared by the tests in this class.</param>
/// <param name="logCapturingFactory">The in-memory server factory that keeps the log entries, for the tests that check the log.</param>
public class XmlEndpointsTests(RestServerFactory factory, LogCapturingRestServerFactory logCapturingFactory)
    : IClassFixture<RestServerFactory>, IClassFixture<LogCapturingRestServerFactory>
{
    // Mustang CLI rejects files smaller than about 200 bytes with "File too small", so the root is padded.
    // A larger file with an unknown root element makes Mustang CLI write a Java stack trace to standard error.
    private static readonly string UnsupportedRootXml = "<root>" + string.Concat(Enumerable.Repeat("<a>1</a>", 40)) + "</root>";

    // The Factur-X sample with a wrong grand total. Mustang CLI completes the validation and reports schematron errors.
    private static readonly string InvoiceWithCalculationErrorXml = Regex.Replace(
        File.ReadAllText(SampleFiles.FacturXXmlPath),
        "(<ram:GrandTotalAmount[^>]*>)[^<]*",
        "${1}99999.99");

    // A UBL invoice without a CustomizationID. The XML validation of Mustang CLI 2.27.0 stops with a
    // NullPointerException and the report contains the Java stack trace (exception type 22).
    private const string UblInvoiceWithoutCustomizationIdXml =
        """<?xml version="1.0" encoding="UTF-8"?><Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2" """ +
        """xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">""" +
        """<cbc:ID>INVOICE-WITHOUT-CUSTOMIZATION-ID</cbc:ID><cbc:Note>Test invoice</cbc:Note></Invoice>""";

    // XML without end tags. Mustang CLI cannot parse it and reports exception type 8.
    private const string MalformedInvoiceXml =
        """<?xml version="1.0" encoding="UTF-8"?><rsm:CrossIndustryInvoice xmlns:rsm="urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100">""" +
        """<rsm:ExchangedDocument><rsm:ID>MALFORMED-INVOICE-WITHOUT-END-TAGS</rsm:ID>""";

    /// <summary>
    /// Verifies that validating malformed XML returns the InvalidFileFormat error code.
    /// </summary>
    [Fact]
    public async Task WhenXmlIsMalformedThenErrorCodeIsInvalidFileFormat()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(MalformedInvoiceXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidFileFormat, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that a validation that stops with a Mustang exception returns the GenericXmlValidationException error code.
    /// </summary>
    [Fact]
    public async Task WhenXmlValidationStopsWithExceptionThenErrorCodeIsGenericXmlValidationException()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UblInvoiceWithoutCustomizationIdXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.GenericXmlValidationException, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that the validation report does not contain the Java stack trace of a Mustang exception.
    /// </summary>
    [Fact]
    public async Task WhenXmlValidationStopsWithExceptionThenReportDoesNotContainStackTrace()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UblInvoiceWithoutCustomizationIdXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("org.mustangproject", body?.ValidationReport ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the validation report keeps the message of a Mustang exception.
    /// </summary>
    [Fact]
    public async Task WhenXmlValidationStopsWithExceptionThenReportContainsExceptionMessage()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UblInvoiceWithoutCustomizationIdXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Contains("\"contextProfile\" is null", body?.ValidationReport ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the endpoint writes the Java stack trace that it removes from the report to the Debug log.
    /// The category filter excludes the standard error output that Mustang CLI service also writes at Debug level.
    /// </summary>
    [Fact]
    public async Task WhenXmlValidationStopsWithExceptionThenStackTraceIsWrittenToDebugLog()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = logCapturingFactory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UblInvoiceWithoutCustomizationIdXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);

        Assert.Contains(
            logCapturingFactory.LoggerProvider.Entries,
            entry => entry is { Category: nameof(XmlEndpoints), Level: LogLevel.Debug }
                && entry.Message.Contains("org.mustangproject.validator.XMLValidator", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that validating an invoice with validation errors returns 200 OK, because the validation completed.
    /// </summary>
    [Fact]
    public async Task WhenInvoiceHasValidationErrorsThenValidateReturnsOk()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(InvoiceWithCalculationErrorXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Verifies that validating an invoice with validation errors returns the Success error code.
    /// </summary>
    [Fact]
    public async Task WhenInvoiceHasValidationErrorsThenErrorCodeIsSuccess()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(InvoiceWithCalculationErrorXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.Success, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that validating an invoice with validation errors reports it as not valid.
    /// </summary>
    [Fact]
    public async Task WhenInvoiceHasValidationErrorsThenValidateReportsIsNotValid()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(InvoiceWithCalculationErrorXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.False(body?.IsValid);
    }

    /// <summary>
    /// Verifies that validating well-formed XML that is not an e-invoice returns 400 Bad Request.
    /// </summary>
    [Fact]
    public async Task WhenXmlIsNotAnInvoiceThenValidateReturnsBadRequest()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile("<a/>", "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Verifies that validating a small well-formed XML file that is not an e-invoice returns the InvalidFileFormat error code.
    /// </summary>
    [Fact]
    public async Task WhenXmlIsNotAnInvoiceThenErrorCodeIsInvalidFileFormat()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile("<a/>", "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidFileFormat, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that validating XML with an unknown root element returns the XmlDataNotFound error code.
    /// </summary>
    [Fact]
    public async Task WhenXmlRootIsNotSupportedThenErrorCodeIsXmlDataNotFound()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UnsupportedRootXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.XmlDataNotFound, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that the diagnostics of a failed validation keep the message of the Mustang CLI.
    /// </summary>
    [Fact]
    public async Task WhenValidationFailsWithExceptionThenDiagnosticsContainMustangMessage()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UnsupportedRootXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Contains("Unsupported root element", body?.DiagnosticsErrorMessage ?? string.Empty, StringComparison.Ordinal);
    }
    /// <summary>
    /// Verifies that uploading a non-XML file to an XML endpoint returns 400 Bad Request.
    /// </summary>
    /// <param name="url">The XML endpoint URL under test.</param>
    [Theory]
    [InlineData("/api/xml/validate")]
    [InlineData("/api/xml/convert-to-pdf")]
    public async Task WhenUploadedFileIsNotXmlThenReturnsBadRequest(string url)
    {
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile("plain text", "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync(url, form, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Verifies that validating a non-XML file returns the InvalidFileFormat error code.
    /// </summary>
    [Fact]
    public async Task WhenValidatedFileIsNotXmlThenErrorCodeIsInvalidFileFormat()
    {
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile("plain text", "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidFileFormat, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that converting a non-XML file to PDF returns the InvalidFileFormat error code.
    /// </summary>
    [Fact]
    public async Task WhenConvertedFileIsNotXmlThenErrorCodeIsInvalidFileFormat()
    {
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile("plain text", "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/convert-to-pdf", form, TestContext.Current.CancellationToken);
        ConvertXmlToPdfResponse? body = await response.Content.ReadFromJsonAsync<ConvertXmlToPdfResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidFileFormat, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that converting with an unsupported language returns the InvalidRequest error code.
    /// </summary>
    [Fact]
    public async Task WhenConvertLanguageIsUnsupportedThenErrorCodeIsInvalidRequest()
    {
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFromPath(SampleFiles.FacturXXmlPath);

        using HttpResponseMessage response = await client.PostAsync("/api/xml/convert-to-pdf?language=xx", form, TestContext.Current.CancellationToken);
        ConvertXmlToPdfResponse? body = await response.Content.ReadFromJsonAsync<ConvertXmlToPdfResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidRequest, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that converting a valid Factur-X XML with an explicit supported language returns PDF content.
    /// </summary>
    [Fact]
    public async Task WhenConvertLanguageIsSpecifiedThenConvertToPdfReturnsPdfContent()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFromPath(SampleFiles.FacturXXmlPath);

        using HttpResponseMessage response = await client.PostAsync("/api/xml/convert-to-pdf?language=de", form, TestContext.Current.CancellationToken);
        ConvertXmlToPdfResponse? body = await response.Content.ReadFromJsonAsync<ConvertXmlToPdfResponse>(TestContext.Current.CancellationToken);

        Assert.NotEmpty(body?.Pdf ?? []);
    }

    /// <summary>
    /// Verifies that a request that is not multipart/form-data is not processed successfully.
    /// </summary>
    /// <param name="url">The XML endpoint URL under test.</param>
    [Theory]
    [InlineData("/api/xml/validate")]
    [InlineData("/api/xml/convert-to-pdf")]
    public async Task WhenRequestIsNotMultipartThenDoesNotSucceed(string url)
    {
        using HttpClient client = factory.CreateApiClient();
        using StringContent content = new("<invoice/>", System.Text.Encoding.UTF8, "application/xml");

        using HttpResponseMessage response = await client.PostAsync(url, content, TestContext.Current.CancellationToken);

        Assert.False(response.IsSuccessStatusCode);
    }

    /// <summary>
    /// Verifies that validating a valid Factur-X invoice returns 200 OK.
    /// </summary>
    [Fact]
    public async Task WhenFacturXXmlIsValidThenValidateReturnsOk()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFromPath(SampleFiles.FacturXXmlPath);

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Verifies that validating a valid Factur-X invoice reports it as valid.
    /// </summary>
    [Fact]
    public async Task WhenFacturXXmlIsValidThenValidateReportsIsValid()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFromPath(SampleFiles.FacturXXmlPath);

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.True(body?.IsValid);
    }

    /// <summary>
    /// Verifies that XML extracted from a valid ZUGFeRD PDF can be converted back to a PDF.
    /// </summary>
    [Fact]
    public async Task WhenXmlIsExtractedFromZugferdPdfThenConvertToPdfReturnsPdfContent()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent pdfForm = MultipartContentFactory.CreateFromPath(SampleFiles.ZugferdPdfPath);
        using HttpResponseMessage extractResponse = await client.PostAsync("/api/pdf/extract-zugferd-xml", pdfForm, TestContext.Current.CancellationToken);
        ExtractXmlFromPdfResponse? extracted = await extractResponse.Content.ReadFromJsonAsync<ExtractXmlFromPdfResponse>(TestContext.Current.CancellationToken);
        using MultipartFormDataContent xmlForm = MultipartContentFactory.CreateFile(extracted?.Xml ?? string.Empty, "extracted.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/convert-to-pdf", xmlForm, TestContext.Current.CancellationToken);
        ConvertXmlToPdfResponse? body = await response.Content.ReadFromJsonAsync<ConvertXmlToPdfResponse>(TestContext.Current.CancellationToken);

        Assert.NotEmpty(body?.Pdf ?? []);
    }

    /// <summary>
    /// Verifies that the diagnostics of a failed validation do not contain Java stack frames.
    /// </summary>
    [Fact]
    public async Task WhenValidationFailsWithExceptionThenDiagnosticsDoNotContainStackFrames()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UnsupportedRootXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("\tat ", body?.DiagnosticsErrorMessage ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the diagnostics of a failed validation do not contain the path of the temporary upload file.
    /// </summary>
    [Fact]
    public async Task WhenValidationFailsWithExceptionThenDiagnosticsDoNotContainTemporaryPath()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(UnsupportedRootXml, "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        FileValidationResponse? body = await response.Content.ReadFromJsonAsync<FileValidationResponse>(TestContext.Current.CancellationToken);

        Assert.DoesNotContain(Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar), body?.DiagnosticsErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
