using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// Tests that the server accepts uploads of the documented maximum size of 100 MB.
/// </summary>
/// <param name="factory">The in-memory server factory shared by the tests in this class.</param>
public class UploadLimitTests(RestServerFactory factory) : IClassFixture<RestServerFactory>
{
    /// <summary>
    /// Maximum size of one uploaded file, in bytes, as documented in the README: 100 MB.
    /// </summary>
    private const long MaxUploadSize = 100 * 1024 * 1024;

    /// <summary>
    /// Verifies that Kestrel accepts a request body that carries an upload of the documented size.
    /// </summary>
    /// <remarks>
    /// Regression test: Kestrel kept its default limit of 30,000,000 bytes because the "Kestrel:Limits" section
    /// in appsettings is not applied to endpoints that are configured in "Kestrel:Endpoints". Larger uploads
    /// ended with HTTP 413 before the limit was set in Program.cs.
    /// </remarks>
    [Fact]
    public void WhenServerStartsThenKestrelAcceptsTheDocumentedUploadSize()
    {
        KestrelServerOptions options = factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;

        Assert.True(options.Limits.MaxRequestBodySize >= MaxUploadSize);
    }

    /// <summary>
    /// Verifies that the form reader accepts the multipart form-data body of an upload of the documented size.
    /// </summary>
    /// <remarks>
    /// The form reader limit is independent of the Kestrel limit. Program.cs lowers it to the configured upload
    /// size, so that a request cannot push more multipart data through than the documented upload limit allows.
    /// </remarks>
    [Fact]
    public void WhenServerStartsThenFormReaderAcceptsTheDocumentedUploadSize()
    {
        FormOptions options = factory.Services.GetRequiredService<IOptions<FormOptions>>().Value;

        Assert.True(options.MultipartBodyLengthLimit >= MaxUploadSize);
    }
}
