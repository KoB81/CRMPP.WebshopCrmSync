namespace CRMPP.Application.Interfaces;

public interface ICrmSyncJobService
{
    /// <summary>
    /// Enqueues a pending <c>CrmSyncJob</c> for the given customer.
    /// Does NOT call <c>SaveChanges</c> — the caller controls the transaction boundary.
    /// </summary>
    Task EnqueueAsync(Guid customerId, string syncAction, CancellationToken ct = default);
}
