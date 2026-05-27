namespace CRMPP.Domain.Entities;

/// <summary>
/// A single CRM push attempt for one customer.
/// Enables per-customer retry tracking and error visibility
/// independently of the broader sync run.
/// </summary>
public class CrmSyncJob
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>upsert_contact | update_lifecycle | full_sync</summary>
    public string SyncAction { get; set; } = string.Empty;

    /// <summary>pending | running | completed | failed</summary>
    public string SyncStatus { get; set; } = CrmSyncStatuses.Pending;

    public int RetryCount { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Customer Customer { get; set; } = null!;
}
