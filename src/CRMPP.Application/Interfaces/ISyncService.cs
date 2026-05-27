namespace CRMPP.Application.Interfaces;

public interface ISyncService
{
    Task SyncOrdersAsync(CancellationToken cancellationToken = default);
    Task SyncRefundsAsync(CancellationToken cancellationToken = default);
    Task SyncCustomersToCrmAsync(CancellationToken cancellationToken = default);
}
