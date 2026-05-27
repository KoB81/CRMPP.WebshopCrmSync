using CRMPP.Application.Reports;

namespace CRMPP.Application.Interfaces;

/// <summary>
/// Read-only queries over <c>sync_runs</c> and <c>sync_failures</c>.
/// </summary>
public interface ISyncHealthReportService
{
    /// <summary>
    /// Returns overall sync run statistics and the <paramref name="recentFailureCount"/>
    /// most recent record-level failures.
    /// </summary>
    Task<SyncHealthReportDto> GetAsync(
        int recentFailureCount = 20, CancellationToken ct = default);
}
