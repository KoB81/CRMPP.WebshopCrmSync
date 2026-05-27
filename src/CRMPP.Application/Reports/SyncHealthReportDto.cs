namespace CRMPP.Application.Reports;

/// <summary>Operational health summary: sync run stats and recent record-level failures.</summary>
public record SyncHealthReportDto(
    int       TotalSyncRuns,
    int       CompletedRuns,
    int       FailedRuns,
    int       PartialRuns,
    int       TotalRecordsProcessed,
    int       TotalRecordsFailed,
    decimal   SuccessRate,
    DateTime? LastSuccessfulSyncAt,
    DateTime? LastSyncAt,
    IReadOnlyList<SyncFailureSummaryDto> RecentFailures,
    DateTime  GeneratedAt);

/// <summary>Single record-level failure entry for the health report.</summary>
public record SyncFailureSummaryDto(
    Guid?    SyncRunId,
    string   EntityType,
    string?  ExternalReference,
    string   ErrorMessage,
    string?  FailureStage,
    DateTime CreatedAt);
