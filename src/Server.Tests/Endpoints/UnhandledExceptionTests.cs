using System.Net;
using System.Net.Http.Json;

using Docentric.EInvoice.Validator.RestServer.Contracts;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Tests the response for an unhandled exception in the Production environment.
/// </summary>
/// <param name="factory">The in-memory Production server factory with a failing service registration.</param>
public class UnhandledExceptionTests(FailingProductionRestServerFactory factory) : IClassFixture<FailingProductionRestServerFactory>
{
    /// <summary>
    /// Verifies that an unhandled exception returns 500 Internal Server Error.
    /// </summary>
    [Fact]
    public async Task WhenEndpointThrowsThenReturnsInternalServerError()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    /// <summary>
    /// Verifies that an unhandled exception returns a JSON body with the InternalServerError error code.
    /// </summary>
    [Fact]
    public async Task WhenEndpointThrowsThenErrorCodeIsInternalServerError()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/health", TestContext.Current.CancellationToken);
        BaseFileOperationResponse? body = await response.Content.ReadFromJsonAsync<BaseFileOperationResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.InternalServerError, body?.ErrorCode);
    }

    /// <summary>
    /// Verifies that the response for an unhandled exception does not contain the exception message.
    /// </summary>
    [Fact]
    public async Task WhenEndpointThrowsThenResponseDoesNotContainExceptionDetails()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/health", TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("secret-folder", body, StringComparison.OrdinalIgnoreCase);
    }
}
