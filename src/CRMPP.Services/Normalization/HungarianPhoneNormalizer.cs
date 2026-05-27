namespace CRMPP.Services.Normalization;

/// <summary>
/// Normalizes Hungarian phone numbers to the E.164 international format (+36XXXXXXXXX).
/// Handles the three common local and semi-international notations used in Hungary.
/// Non-Hungarian formats are passed through the generic strip-and-validate path.
/// </summary>
internal static class HungarianPhoneNormalizer
{
    /// <summary>
    /// Normalizes a phone number string.
    /// Returns <c>null</c> when the result would have fewer than 7 digits,
    /// or when the input is null/whitespace.
    /// </summary>
    internal static string? Normalize(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        // Strip everything except digits and a leading '+'
        var stripped = new string(
            phone.Where((c, i) => char.IsDigit(c) || (c == '+' && i == 0)).ToArray());

        // Hungarian local format: 06XXXXXXXX → +36XXXXXXXX
        if (stripped.StartsWith("06"))
            stripped = "+36" + stripped[2..];

        // Hungarian international without '+': 0036XXXXXXXX → +36XXXXXXXX
        else if (stripped.StartsWith("0036"))
            stripped = "+36" + stripped[4..];

        // Digits-only international with country code 36 and enough digits: 36XXXXXXXXX → +36XXXXXXXXX
        // (avoids accidentally prefixing a random 7-digit number that starts with "36")
        else if (!stripped.StartsWith('+') && stripped.StartsWith("36") && stripped.Length >= 11)
            stripped = "+" + stripped;

        var digitCount = stripped.Count(char.IsDigit);
        return digitCount >= 7 ? stripped : null;
    }
}
