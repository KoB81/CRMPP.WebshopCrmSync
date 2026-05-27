using System.Text.RegularExpressions;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using Microsoft.Extensions.Options;

namespace CRMPP.Services.Normalization;

/// <summary>
/// Enhanced customer field normalization.
/// <list type="bullet">
///   <item>Email: Gmail-specific rules (dot removal, alias stripping, googlemail→gmail)
///   applied only to Gmail domains. Non-Gmail domains: trim + lowercase only.</item>
///   <item>Phone: Hungarian format conversion (06xxx→+36xxx) when configured.
///   Falls back to generic strip-and-validate for other country codes.</item>
///   <item>Name: trim + collapse internal whitespace. Accents preserved in display form.</item>
/// </list>
/// </summary>
public class CustomerNormalizationService : ICustomerNormalizationService
{
    private readonly NormalizationOptions _options;
    private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);

    public CustomerNormalizationService(IOptions<NormalizationOptions> options)
    {
        _options = options.Value;
    }

    public string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return email?.Trim() ?? string.Empty;

        var trimmed = email.Trim().ToLowerInvariant();
        var atIdx   = trimmed.LastIndexOf('@');

        // Not a valid email shape — return trimmed+lowercased as-is
        if (atIdx < 1 || atIdx == trimmed.Length - 1)
            return trimmed;

        var local  = trimmed[..atIdx];
        var domain = trimmed[(atIdx + 1)..];

        var (normLocal, normDomain) = GmailNormalizer.Normalize(local, domain);
        return $"{normLocal}@{normDomain}";
    }

    public string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        return _options.PhoneCountryCode == "HU"
            ? HungarianPhoneNormalizer.Normalize(phone)
            : FallbackPhoneNormalize(phone);
    }

    public string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return name?.Trim() ?? string.Empty;

        // Trim edges, collapse runs of internal whitespace to a single space
        return MultiSpace.Replace(name.Trim(), " ");
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Generic phone normalization for non-HU country codes:
    /// strip non-digits except leading '+', require at least 7 digits.
    /// </summary>
    private static string? FallbackPhoneNormalize(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        var stripped = new string(
            phone.Where((c, i) => char.IsDigit(c) || (c == '+' && i == 0)).ToArray());

        return stripped.Count(char.IsDigit) >= 7 ? stripped : null;
    }
}
