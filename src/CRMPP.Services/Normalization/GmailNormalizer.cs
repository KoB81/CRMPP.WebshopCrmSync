namespace CRMPP.Services.Normalization;

/// <summary>
/// Applies Gmail-specific email normalization rules.
/// Only used when the domain is gmail.com or googlemail.com.
/// All other domains pass through unchanged.
/// </summary>
internal static class GmailNormalizer
{
    private static readonly HashSet<string> GmailDomains =
        new(StringComparer.OrdinalIgnoreCase) { "gmail.com", "googlemail.com" };

    /// <summary>
    /// Returns the normalized (local, domain) tuple for a given email local part and domain.
    /// </summary>
    internal static (string Local, string Domain) Normalize(string localPart, string domain)
    {
        // Normalize domain: googlemail → gmail
        var normalizedDomain = GmailDomains.Contains(domain) ? "gmail.com" : domain;

        // Non-Gmail domains: return as-is (already lowercased and trimmed by the caller)
        if (!normalizedDomain.Equals("gmail.com", StringComparison.Ordinal))
            return (localPart, normalizedDomain);

        // Gmail: strip the + alias portion  (john.doe+newsletter → john.doe)
        var withoutAlias = localPart.Contains('+')
            ? localPart[..localPart.IndexOf('+')]
            : localPart;

        // Gmail: dots in the local part are insignificant (john.doe → johndoe)
        var withoutDots = withoutAlias.Replace(".", string.Empty);

        return (withoutDots, "gmail.com");
    }

    internal static bool IsGmailDomain(string domain) => GmailDomains.Contains(domain);
}
