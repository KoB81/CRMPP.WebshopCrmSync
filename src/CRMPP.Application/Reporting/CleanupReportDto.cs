namespace CRMPP.Application.Reporting;

/// <summary>
/// Operational summary for a single sync run.
/// Returned by <c>ICleanupReportService.BuildAsync</c> and suitable for logging,
/// a dashboard endpoint, or a periodic email digest.
/// </summary>
public record CleanupReportDto(
    Guid     SyncRunId,
    DateTime GeneratedAt,

    /// <summary>Orders that completed the full pipeline (raw → customer → order → metrics).</summary>
    int OrdersProcessed,

    /// <summary>Orders skipped because they failed critical validation.</summary>
    int OrdersSkippedValidation,

    /// <summary>New <c>Customer</c> records inserted during this sync run.</summary>
    int CustomersCreated,

    /// <summary>Existing customers that were automatically matched and re-attached (score ≥ threshold).</summary>
    int CustomersAutoMatched,

    /// <summary>
    /// <c>CustomerMergeCandidate</c> rows created — these need human review.
    /// </summary>
    int MergeCandidatesCreated,

    /// <summary>SyncFailure rows created with FailureStage = "validation".</summary>
    int ValidationFailures,

    /// <summary>Total anomalies found by the reconciliation pass (0 if reconciliation is disabled).</summary>
    int ReconciliationMismatches,

    IReadOnlyList<string> Anomalies
);
