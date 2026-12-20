using Docentric.EInvoice.Validator.RestServer.Contracts;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Configuration;

/// <summary>
/// Hosts the REST server in memory with a value of <c>MustangCli:JavaMaxHeapSize</c> that is not a Java heap size.
/// </summary>
public sealed class InvalidJavaMaxHeapSizeRestServerFactory : WebApplicationFactory<FileUploadRequest>
{
    /// <summary>
    /// The configured value. It tries to add a second Java option.
    /// </summary>
    public const string InvalidJavaMaxHeapSize = "1G -XX:+UseG1GC";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MustangCli:JavaMaxHeapSize"] = InvalidJavaMaxHeapSize,
            }));
}
