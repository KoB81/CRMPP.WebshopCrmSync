namespace CRMPP.Services.Matching;

/// <summary>
/// Pure scoring logic for customer matching.
/// No database access, no DI — directly testable.
/// <para>
/// Uses a priority chain: the first signal that produces a score above 0 wins.
/// This makes results deterministic and predictable.
/// </para>
/// </summary>
public static class CustomerMatchingScorer
{
    /// <summary>
    /// Scores an incoming customer record against a candidate customer.
    /// </summary>
    /// <returns>
    /// A tuple of (Score 0.00–1.00, Signal name).
    /// Signal is one of: external_id | email | phone_name | phone | name_postal | none.
    /// </returns>
    public static (decimal Score, string Signal) Score(
        string? incomingNormalizedEmail,   string? candidateNormalizedEmail,
        string? incomingExternalId,        string? candidateExternalId,
        string? incomingNormalizedPhone,   string? candidateNormalizedPhone,
        string? incomingComparisonName,    string? candidateComparisonName,
        string? incomingPostalCode,        string? candidatePostalCode)
    {
        // Priority chain — first match above 0 wins

        if (ExactMatch(incomingExternalId, candidateExternalId))
            return (1.00m, "external_id");

        if (ExactMatch(incomingNormalizedEmail, candidateNormalizedEmail))
            return (0.95m, "email");

        if (ExactMatch(incomingNormalizedPhone, candidateNormalizedPhone)
            && NameSimilar(incomingComparisonName, candidateComparisonName))
            return (0.90m, "phone_name");

        if (ExactMatch(incomingNormalizedPhone, candidateNormalizedPhone))
            return (0.75m, "phone");

        if (NameSimilar(incomingComparisonName, candidateComparisonName)
            && ExactMatch(
                incomingPostalCode?.Trim().ToUpperInvariant(),
                candidatePostalCode?.Trim().ToUpperInvariant()))
            return (0.65m, "name_postal");

        return (0.00m, "none");
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────────────────

    private static bool ExactMatch(string? a, string? b)
        => !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) && a == b;

    /// <summary>
    /// Lenient name comparison: checks for exact match OR one name containing the other.
    /// Both inputs should be accent-stripped and lowercased before calling this.
    /// </summary>
    private static bool NameSimilar(string? a, string? b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
            return false;

        return a == b
            || a.Contains(b, StringComparison.Ordinal)
            || b.Contains(a, StringComparison.Ordinal);
    }
}
