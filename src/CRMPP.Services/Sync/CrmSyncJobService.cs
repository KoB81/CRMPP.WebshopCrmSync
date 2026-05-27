using CRMPP.Application.Interfaces;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;

namespace CRMPP.Services.Sync;

/// <summary>
/// Enqueues pending CRM sync jobs. The actual CRM push is handled by the CRM worker.
/// Does NOT call SaveChanges — caller controls the transaction boundary.
/// </summary>
public class CrmSyncJobService : ICrmSyncJobService
{
    private readonly AppDbContext _db;

    public CrmSyncJobService(AppDbContext db) => _db = db;

    public Task EnqueueAsync(Guid customerId, string syncAction, CancellationToken ct = default)
    {
        _db.CrmSyncJobs.Add(new CrmSyncJob
        {
            Id         = Guid.NewGuid(),
            CustomerId = customerId,
            SyncAction = syncAction,
            SyncStatus = CrmSyncStatuses.Pending,
            RetryCount = 0,
            StartedAt  = DateTime.UtcNow,
            CreatedAt  = DateTime.UtcNow,
        });

        return Task.CompletedTask;
    }
}
