namespace CRMPP.Application.Options;

public class NormalizationOptions
{
    public const string Section = "Normalization";

    /// <summary>
    /// ISO 3166-1 alpha-2 country code used to apply country-specific phone normalization.
    /// Default is "HU" (Hungary) — enables local-format conversion (06xxx → +36xxx).
    /// </summary>
    public string PhoneCountryCode { get; set; } = "HU";
}
