using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Services;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Hosts the REST server in memory in the Production environment. The <see cref="JavaService"/> registration
/// throws an exception, so every request that uses it fails with an unhandled exception.
/// </summary>
public sealed class FailingProductionRestServerFactory : WebApplicationFactory<FileUploadRequest>
{
    /// <summary>
    /// The internal path in the message of the unhandled exception. Responses must not contain it.
    /// </summary>
    public const string InternalPath = @"C:\internal\secret-folder\java.exe";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.ConfigureTestServices(services =>
            services.AddSingleton<JavaService>(_ => throw new InvalidOperationException($"Java was not found at {InternalPath}.")));
    }
}
