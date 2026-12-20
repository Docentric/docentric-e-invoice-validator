using Docentric.EInvoice.Validator.RestServer.Contracts;
using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Endpoints;

/// <summary>
/// The data that the validate endpoints read from a Mustang CLI validation report.
/// </summary>
/// <param name="Statuses">The overall and section statuses of the report.</param>
/// <param name="InputError">
/// The error code of the first input error, or <see langword="null"/> when the validation is complete.
/// </param>
/// <param name="SanitizedReport">The report without Java stack traces and file paths.</param>
internal sealed record ValidationReport(MustangValidationStatuses Statuses, ErrorCode? InputError, string SanitizedReport);
