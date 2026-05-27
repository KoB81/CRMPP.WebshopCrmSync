namespace CRMPP.Application.Interfaces;

/// <summary>
/// Regenerates daily sales aggregates and per-customer metric snapshots for
/// all records touched by a sync run. Called automatically at the end of each
/// successful order sync — before the final SaveChanges.
/// Does NOT call SaveChanges itself; the caller owns the transaction.
/// </summary>
public interface IReportingAggregationService
{
    Task RunAsync(Guid syncRunId, CancellationToken ct = default);
}
