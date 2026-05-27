namespace CRMPP.Domain.Entities;

/// <summary>
/// A pair of customers detected as likely duplicates by the normalization pipeline.
/// Requires human review before a merge is performed.
/// </summary>
public class CustomerMergeCandidate
{
    public Guid Id { get; set; }
    public Guid CustomerAId { get; set; }
    public Guid CustomerBId { get; set; }

    /// <summary>0–100 composite match score across email, phone, and name signals.</summary>
    public decimal MatchScore { get; set; }

    // Individual match signals — kept separately so the reviewer can see why they matched
    public bool EmailMatch { get; set; }
    public bool PhoneMatch { get; set; }
    public bool NameMatch { get; set; }

    /// <summary>pending | approved | rejected | merged</summary>
    public string MergeStatus { get; set; } = MergeStatuses.Pending;

    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Customer CustomerA { get; set; } = null!;
    public Customer CustomerB { get; set; } = null!;
}
