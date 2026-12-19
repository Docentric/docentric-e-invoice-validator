using System.Net;
using System.Net.Http.Json;

using Docentric.EInvoice.Validator.RestServer.Contracts;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Tests the error responses of the API for requests that do not reach an API handler or that the handler rejects.
/// </summary>
/// <param name="factory">The in-memory server factory shared by the tests in this class.</param>
public class ApiErrorHandlingTests(RestServerFactory factory) : IClassFixture<RestServerFactory>
{
    /// <summary>
    /// Verifies that an unknown API route returns 404 Not Found and not the web UI.
    /// </summary>
    /// <param name="url">The unknown API URL.</param>
    [Theory]
    [InlineData("/api")]
    [InlineData("/api/doesnotexist")]
    [InlineData("/API/xml/doesnotexist")]
    public async Task WhenApiRouteDoesNotExistThenReturnsNotFound(string url)
    {
        using HttpClient client = factory.CreateApiClient();

        using HttpResponseMessage response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// Verifies that an unknown API route returns a JSON body with the InvalidRequest error code.
    /// </summary>
    [Fact]
    public async Task WhenApiRouteDoesNotExistThenErrorCodeIsInvalidRequest()
    {
        using HttpClient client = factory.CreateApiClient();

        using HttpResponseMessage response = await client.GetAsync("/api/doesnotexist", TestContext.Current.CancellationToken);
        BaseFileOperationResponse? body = await response.Content.ReadFromJsonAsync<BaseFileOperationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidRequest, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that a GET request to a POST endpoint returns 405 Method Not Allowed.
    /// </summary>
    /// <param name="url">The POST endpoint URL under test.</param>
    [Theory]
    [InlineData("/api/xml/validate")]
    [InlineData("/api/xml/convert-to-pdf")]
    [InlineData("/api/pdf/validate-zugferd")]
    [InlineData("/api/pdf/extract-zugferd-xml")]
    public async Task WhenHttpMethodIsNotAllowedThenReturnsMethodNotAllowed(string url)
    {
        using HttpClient client = factory.CreateApiClient();

        using HttpResponseMessage response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    /// <summary>
    /// Verifies that a request with a wrong HTTP method returns a JSON body with the InvalidRequest error code.
    /// </summary>
    [Fact]
    public async Task WhenHttpMethodIsNotAllowedThenErrorCodeIsInvalidRequest()
    {
        using HttpClient client = factory.CreateApiClient();

        using HttpResponseMessage response = await client.GetAsync("/api/xml/validate", TestContext.Current.CancellationToken);
        BaseFileOperationResponse? body = await response.Content.ReadFromJsonAsync<BaseFileOperationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidRequest, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that a request body that is not multipart/form-data returns 415 Unsupported Media Type.
    /// </summary>
    /// <param name="url">The upload endpoint URL under test.</param>
    [Theory]
    [InlineData("/api/xml/validate")]
    [InlineData("/api/xml/convert-to-pdf")]
    [InlineData("/api/pdf/validate-zugferd")]
    [InlineData("/api/pdf/extract-zugferd-xml")]
    public async Task WhenRequestIsNotMultipartThenReturnsUnsupportedMediaType(string url)
    {
        using HttpClient client = factory.CreateApiClient();
        using StringContent content = new("<invoice/>", System.Text.Encoding.UTF8, "application/xml");

        using HttpResponseMessage response = await client.PostAsync(url, content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    /// <summary>
    /// Verifies that a request body that is not multipart/form-data returns a JSON body with the InvalidRequest error code.
    /// </summary>
    [Fact]
    public async Task WhenRequestIsNotMultipartThenErrorCodeIsInvalidRequest()
    {
        using HttpClient client = factory.CreateApiClient();
        using StringContent content = new("<invoice/>", System.Text.Encoding.UTF8, "application/xml");

        using HttpResponseMessage response = await client.PostAsync("/api/xml/validate", content, TestContext.Current.CancellationToken);
        BaseFileOperationResponse? body = await response.Content.ReadFromJsonAsync<BaseFileOperationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidRequest, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that a multipart request without a "file" part returns 400 Bad Request.
    /// </summary>
    /// <param name="url">The upload endpoint URL under test.</param>
    [Theory]
    [InlineData("/api/xml/validate")]
    [InlineData("/api/xml/convert-to-pdf")]
    [InlineData("/api/pdf/validate-zugferd")]
    [InlineData("/api/pdf/extract-zugferd-xml")]
    public async Task WhenFilePartIsMissingThenReturnsBadRequest(string url)
    {
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateWithoutFile();

        using HttpResponseMessage response = await client.PostAsync(url, form, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Verifies that a multipart request without a "file" part returns the InvalidRequest error code.
    /// </summary>
    /// <param name="url">The upload endpoint URL under test.</param>
    [Theory]
    [InlineData("/api/xml/validate")]
    [InlineData("/api/xml/convert-to-pdf")]
    [InlineData("/api/pdf/validate-zugferd")]
    [InlineData("/api/pdf/extract-zugferd-xml")]
    public async Task WhenFilePartIsMissingThenErrorCodeIsInvalidRequest(string url)
    {
        using HttpClient client = factory.CreateApiClient();
        using MultipartFormDataContent form = MultipartContentFactory.CreateWithoutFile();

        using HttpResponseMessage response = await client.PostAsync(url, form, TestContext.Current.CancellationToken);
        BaseFileOperationResponse? body = await response.Content.ReadFromJsonAsync<BaseFileOperationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InvalidRequest, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that the API documentation is still available. It is under /api, but it is not handled by the API fallback.
    /// </summary>
    /// <param name="url">The documentation URL.</param>
    [Theory]
    [InlineData("/api/docs/swagger/index.html")]
    [InlineData("/api/docs/redoc/index.html")]
    [InlineData("/openapi/v1.json")]
    public async Task WhenApiDocumentationIsRequestedThenReturnsOk(string url)
    {
        using HttpClient client = factory.CreateApiClient();

        using HttpResponseMessage response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Verifies that a client route outside /api returns the web UI.
    /// </summary>
    /// <param name="url">The client route.</param>
    [Theory]
    [InlineData("/about")]
    [InlineData("/error")]
    [InlineData("/apidocs")]
    public async Task WhenClientRouteIsRequestedThenReturnsWebUi(string url)
    {
        using HttpClient client = factory.CreateApiClient();

        using HttpResponseMessage response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }
}
