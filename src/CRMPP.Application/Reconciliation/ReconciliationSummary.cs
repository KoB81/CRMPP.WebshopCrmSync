namespace CRMPP.Application.Reconciliation;

/// <summary>
/// Result of a reconciliation pass. Read-only — surfacing anomalies for logging
/// and the cleanup report. Does not modify any data.
/// </summary>
public record ReconciliationSummary(
    /// <summary>Raw webshop order records that have no matching canonical order.</summary>
    int RawOrdersWithNoCanonical,

    /// <summary>Canonical orders whose raw payload is missing from the raw table.</summary>
    int CanonicalOrdersWithNoRaw,

    /// <summary>Refund records whose parent order ID does not exist in the orders table.</summary>
    int OrphanedRefunds,

    /// <summary>Customers who have linked orders but TotalOrders is still 0 (stale metrics).</summary>
    int CustomersWithStaleMetrics,

    /// <summary>Customers touched by the sync run with no pending CRM sync job.</summary>
    int MissingCrmJobs,

    /// <summary>Human-readable anomaly descriptions for logging and the cleanup report.</summary>
    IReadOnlyList<string> Anomalies
);
