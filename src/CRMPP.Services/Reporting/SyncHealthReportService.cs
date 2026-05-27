using CRMPP.Application.Interfaces;
using CRMPP.Application.Reports;
using CRMPP.Domain;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Services.Reporting;

/// <summary>
/// Reads from <c>sync_runs</c> and <c>sync_failures</c> to produce an operational health summary.
/// </summary>
public class SyncHealthReportService : ISyncHealthReportService
{
    private readonly AppDbContext _db;

    public SyncHealthReportService(AppDbContext db) => _db = db;

    public async Task<SyncHealthReportDto> GetAsync(
        int recentFailureCount = 20, CancellationToken ct = default)
    {
        // Load all sync run records for stats (row count is bounded — one run per interval)
        var runs = await _db.SyncRuns
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync(ct);

        var completed  = runs.Count(r => r.SyncStatus == SyncStatuses.Completed);
        var failed     = runs.Count(r => r.SyncStatus == SyncStatuses.Failed);
        var partial    = runs.Count(r => r.SyncStatus == SyncStatuses.PartialSuccess);
        var successRate = runs.Count > 0
            ? Math.Round((decimal)completed / runs.Count, 4)
            : 0m;

        var lastSuccessful = runs
            .Where(r => r.SyncStatus == SyncStatuses.Completed && r.FinishedAt.HasValue)
            .Select(r => r.FinishedAt)
            .FirstOrDefault();

        var lastSync = runs.Select(r => r.StartedAt).FirstOrDefault();

        var recentFailures = await _db.SyncFailures
            .OrderByDescending(f => f.CreatedAt)
            .Take(recentFailureCount)
            .Select(f => new SyncFailureSummaryDto(
                f.SyncRunId,
                f.EntityType,
                f.ExternalReference,
                f.ErrorMessage,
                f.FailureStage,
                f.CreatedAt))
            .ToListAsync(ct);

        return new SyncHealthReportDto(
            TotalSyncRuns:        runs.Count,
            CompletedRuns:        completed,
            FailedRuns:           failed,
            PartialRuns:          partial,
            TotalRecordsProcessed: runs.Sum(r => r.RecordsProcessed),
            TotalRecordsFailed:    runs.Sum(r => r.RecordsFailed),
            SuccessRate:           successRate,
            LastSuccessfulSyncAt:  lastSuccessful,
            LastSyncAt:            runs.Count > 0 ? (DateTime?)lastSync : null,
            RecentFailures:        recentFailures,
            GeneratedAt:           DateTime.UtcNow);
    }
}
