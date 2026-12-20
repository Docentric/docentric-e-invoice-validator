using System.Net;
using System.Net.Http.Json;

using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Tests.Services;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Tests the response of an endpoint with the long-running timeout policy when the request takes too long.
/// Mustang CLI must run, so the tests are skipped when Java is not installed.
/// </summary>
/// <param name="factory">The in-memory server factory with a short long-running timeout.</param>
public class RequestTimeoutTests(ShortTimeoutRestServerFactory factory) : IClassFixture<ShortTimeoutRestServerFactory>
{
    /// <summary>
    /// Verifies that a validation that takes longer than the long-running timeout returns 408 Request Timeout.
    /// </summary>
    [Fact]
    public async Task WhenValidationTakesTooLongThenReturnsRequestTimeout()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(File.ReadAllText(SampleFiles.FacturXXmlPath), "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.RequestTimeout, response.StatusCode);
    }

    /// <summary>
    /// Verifies that a validation that takes longer than the long-running timeout returns the ProcessingTimeout error code.
    /// </summary>
    [Fact]
    public async Task WhenValidationTakesTooLongThenErrorCodeIsProcessingTimeout()
    {
        Assert.SkipUnless(JavaTestHelper.IsJavaInstalled, JavaTestHelper.SkipReason);
        using HttpClient client = factory.CreateClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateFile(File.ReadAllText(SampleFiles.FacturXXmlPath), "invoice.xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", form, TestContext.Current.CancellationToken);
        BaseFileOperationResponse? body = await response.Content.ReadFromJsonAsync<BaseFileOperationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.ProcessingTimeout, body?.ErrorCode);
    }
}
