using Microsoft.Extensions.Logging;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Endpoints;

/// <summary>
/// A log entry that <see cref="CapturingLoggerProvider"/> received.
/// </summary>
/// <param name="Category">The category of the logger that wrote the entry.</param>
/// <param name="Level">The log level of the entry.</param>
/// <param name="Message">The formatted message of the entry.</param>
public sealed record CapturedLogEntry(string Category, LogLevel Level, string Message);
