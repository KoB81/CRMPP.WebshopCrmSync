using CRMPP.Application.Reconciliation;

namespace CRMPP.Application.Interfaces;

public interface IDataReconciliationService
{
    /// <summary>
    /// Runs read-only consistency checks between raw imported payloads and the normalized operational tables.
    /// Returns a summary of anomalies found. Does not modify any data.
    /// </summary>
    Task<ReconciliationSummary> ReconcileAsync(Guid syncRunId, CancellationToken ct = default);
}
