namespace CRMPP.Domain.Entities;

/// <summary>
/// Tracks the current sync state for a customer in the CRM system.
/// One row per customer — updated each time a CRM push succeeds or fails.
/// </summary>
public class CrmCustomer
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>The ID assigned by the CRM system (e.g. HubSpot contact ID).</summary>
    public string CrmCustomerId { get; set; } = string.Empty;

    public string? CrmLifecycleStage { get; set; }
    public DateTime? CrmLastSyncedAt { get; set; }

    /// <summary>synced | pending | failed</summary>
    public string SyncStatus { get; set; } = CrmSyncStatuses.Pending;

    public string? LastSyncError { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Customer Customer { get; set; } = null!;
}
