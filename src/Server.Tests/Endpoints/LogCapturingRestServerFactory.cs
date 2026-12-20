using Docentric.EInvoice.Validator.RestServer.Contracts;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Hosts the REST server in memory and keeps all its log entries from Debug level up.
/// </summary>
public sealed class LogCapturingRestServerFactory : WebApplicationFactory<FileUploadRequest>
{
    /// <summary>
    /// Gets the provider that keeps the log entries of the server.
    /// </summary>
    public CapturingLoggerProvider LoggerProvider { get; } = new();

    /// <summary>
    /// Creates a client that talks HTTPS and does not follow redirects, so HTTPS redirection does not interfere.
    /// </summary>
    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureLogging(logging => logging
            .AddProvider(LoggerProvider)
            // A rule for one provider has priority over the log levels in appsettings.json.
            .AddFilter<CapturingLoggerProvider>(null, LogLevel.Debug));
}
