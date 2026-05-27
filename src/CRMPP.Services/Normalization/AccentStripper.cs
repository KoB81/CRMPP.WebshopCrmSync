using System.Globalization;
using System.Text;

namespace CRMPP.Services.Normalization;

/// <summary>
/// Strips diacritical marks (accents) from a string to produce a comparison-friendly form.
/// Used internally by the customer matching logic — display names keep their accents in the DB.
/// </summary>
/// <example>
/// "Anna Kovács" → "Anna Kovacs"
/// "Müller" → "Muller"
/// </example>
public static class AccentStripper
{
    /// <summary>
    /// Returns the input string with all diacritical marks removed, using Unicode NFD decomposition.
    /// The result is NOT lowercased — callers add <c>.ToLowerInvariant()</c> as needed.
    /// </summary>
    public static string Strip(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        // Decompose characters into base + combining marks (NFD form)
        var decomposed = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            // Skip non-spacing mark category (the diacritical parts)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        // Recompose to NFC form (canonical Unicode form)
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
