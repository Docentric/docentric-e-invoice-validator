using Docentric.EInvoice.Validator.RestServer.Configuration;
using Docentric.EInvoice.Validator.RestServer.Contracts;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Hosts the REST server in memory with a short timeout for the endpoints that use the long-running timeout policy.
/// </summary>
public sealed class ShortTimeoutRestServerFactory : WebApplicationFactory<FileUploadRequest>
{
    /// <summary>
    /// The timeout of the long-running policy. Mustang CLI needs more time than this to validate a file.
    /// </summary>
    public static readonly TimeSpan LongRunningTimeout = TimeSpan.FromMilliseconds(200);

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureTestServices(services =>
            services.PostConfigure<RequestTimeoutOptions>(options =>
            {
                // Only the timeout changes. The other settings come from the server, so the tests check its status code.
                RequestTimeoutPolicy policy = options.Policies[Constants.RequestTimeouts.LongRunningPolicy];
                options.Policies[Constants.RequestTimeouts.LongRunningPolicy] = new RequestTimeoutPolicy
                {
                    Timeout = LongRunningTimeout,
                    TimeoutStatusCode = policy.TimeoutStatusCode,
                    WriteTimeoutResponse = policy.WriteTimeoutResponse
                };
            }));
}
