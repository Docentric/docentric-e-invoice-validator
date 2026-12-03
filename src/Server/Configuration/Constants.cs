namespace Docentric.EInvoice.Validator.RestServer.Configuration;

/// <summary>
/// Contains application-wide constant values.
/// </summary>
public static class Constants
{
    /// <summary>
    /// Application-level constants.
    /// </summary>
    public static class Application
    {
        /// <summary>
        /// The default title for the application.
        /// </summary>
        public const string DefaultTitle = "Docentric e-Invoice Document Validator";
    }

    /// <summary>
    /// OpenAPI specification constants.
    /// </summary>
    public static class OpenApi
    {
        /// <summary>
        /// The API version identifier.
        /// </summary>
        public const string Version = "v1";

        /// <summary>
        /// The URI suffix for the OpenAPI specification document.
        /// </summary>
        public const string V1UriSuffix = $"/openapi/{Version}.json";
    }

    /// <summary>
    /// File upload configuration values.
    /// </summary>
    public static class Uploads
    {
        /// <summary>
        /// Configuration key of the maximum size of a single uploaded file, in bytes.
        /// </summary>
        /// <remarks>
        /// The value stays in <c>appsettings.json</c> and <c>appsettings.Docker.json</c>. ASP.NET Core does not
        /// apply the <c>Kestrel:Limits</c> section to endpoints defined in <c>Kestrel:Endpoints</c>, so the
        /// application reads this key itself and sets the Kestrel request body limit in code.
        /// </remarks>
        public const string MaxUploadSizeConfigKey = "Kestrel:Limits:MaxRequestBodySize";

        /// <summary>
        /// Maximum size of a single uploaded file in bytes used when nothing is configured: 100 MB.
        /// </summary>
        public const long DefaultMaxUploadSize = 104_857_600;

        /// <summary>
        /// Bytes the <c>multipart/form-data</c> envelope (part headers and boundary) adds around an uploaded file.
        /// </summary>
        /// <remarks>
        /// Added to the upload size so that a file of exactly the configured maximum still fits in the request body.
        /// </remarks>
        public const int MultipartEnvelopeSize = 8_192;
    }

    /// <summary>
    /// Request timeout configuration values.
    /// </summary>
    public static class RequestTimeouts
    {
        /// <summary>
        /// Default timeout.
        /// </summary>
        public static TimeSpan DefaultTimeout => TimeSpan.FromSeconds(30);

        /// <summary>
        /// Timeout for long-running operations.
        /// </summary>
        public static TimeSpan LongRunning => TimeSpan.FromSeconds(300);

        /// <summary>
        /// Policy name for long-running operations.
        /// </summary>
        public const string LongRunningPolicy = "LongRunning";
    }
}
