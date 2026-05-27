namespace CRMPP.Domain.Entities;

/// <summary>
/// Individual record-level failure within a sync run.
/// Stays unresolved until the record is successfully retried or manually dismissed.
/// </summary>
public class SyncFailure
{
    public Guid Id { get; set; }
    public Guid? SyncRunId { get; set; }

    /// <summary>Which entity type failed — e.g. "order", "refund", "customer".</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>The external ID that failed — e.g. the webshop order ID.</summary>
    public string? ExternalReference { get; set; }

    /// <summary>Where in the pipeline the failure occurred — e.g. "raw_import", "normalization", "crm_push".</summary>
    public string? FailureStage { get; set; }

    public string ErrorMessage { get; set; } = string.Empty;
    public int RetryCount { get; set; }
    public bool Resolved { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public SyncRun? SyncRun { get; set; }
}
