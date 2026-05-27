namespace CRMPP.Application.Interfaces;

/// <summary>
/// Provides field-level normalization for customer data arriving from external systems.
/// Implementations are pure (no DB access) and safe to call from any layer.
/// </summary>
public interface ICustomerNormalizationService
{
    /// <summary>
    /// Normalizes an email address for storage and matching.
    /// For Gmail addresses: removes dots from the local part, strips plus aliases,
    /// and normalizes googlemail.com to gmail.com.
    /// For all other domains: trims whitespace and lowercases only.
    /// The original (display) email should be stored separately in <c>PrimaryEmail</c>.
    /// </summary>
    string NormalizeEmail(string email);

    /// <summary>
    /// Normalizes a phone number for matching.
    /// Applies country-specific rules (e.g. Hungarian 06xxx → +36xxx).
    /// Returns <c>null</c> when the phone cannot be confidently normalized or is too short.
    /// </summary>
    string? NormalizePhone(string? phone);

    /// <summary>
    /// Normalizes a name for display — trims edges and collapses internal whitespace.
    /// Preserves accented characters. Use <c>AccentStripper.Strip</c> for comparison.
    /// </summary>
    string NormalizeName(string name);
}
