namespace CRMPP.Application.Validation;

/// <summary>
/// Result of validating a <c>WebshopOrderDto</c> before it enters the sync pipeline.
/// </summary>
/// <param name="IsValid">
/// False when the record has critical errors that prevent safe processing.
/// The caller should create a <c>SyncFailure</c> and skip the record.
/// </param>
/// <param name="Errors">
/// All errors and warnings found during validation.
/// Critical failures are included alongside non-critical warnings.
/// </param>
public record OrderValidationResult(bool IsValid, IReadOnlyList<string> Errors);
