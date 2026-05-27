using CRMPP.Domain.Entities;

namespace CRMPP.Application.Interfaces;

public interface ICustomerMetricsService
{
    /// <summary>
    /// Recalculates all revenue metrics (TotalOrders, GrossRevenue, RefundedAmount, NetRevenue,
    /// FirstOrderAt, LastOrderAt) and the lifecycle stage for one customer.
    /// Mutates the <paramref name="customer"/> entity in memory — caller must SaveChanges.
    /// </summary>
    Task RecalculateAsync(Customer customer, CancellationToken ct = default);
}
