namespace CRMPP.Domain.Entities;

/// <summary>
/// Tracks how a single canonical customer has been seen across different systems.
/// One customer can have multiple identities — e.g. one from the webshop,
/// one from a previous CRM import.
/// </summary>
public class CustomerIdentity
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>Which system this identity came from — e.g. "webshop", "crm", "manual".</summary>
    public string SourceSystem { get; set; } = string.Empty;

    /// <summary>The ID of this customer in the external system.</summary>
    public string? ExternalCustomerId { get; set; }

    public string? OriginalEmail { get; set; }
    public string? NormalizedEmail { get; set; }
    public string? OriginalPhone { get; set; }
    public string? NormalizedPhone { get; set; }

    /// <summary>
    /// 0–100 confidence that this identity belongs to the canonical customer.
    /// 100 = exact match, lower = fuzzy/inferred.
    /// </summary>
    public decimal? IdentityConfidence { get; set; }

    /// <summary>True for the identity that was used to create the canonical customer record.</summary>
    public bool IsPrimary { get; set; }

    public DateTime CreatedAt { get; set; }

    public Customer Customer { get; set; } = null!;
}
