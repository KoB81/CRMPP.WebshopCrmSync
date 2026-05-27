using CRMPP.Application.Interfaces;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Services.Metrics;

/// <summary>
/// Recalculates all revenue metrics and the lifecycle stage for a single customer.
/// Extracted from <c>WebshopSyncService</c> to make metrics reusable and independently testable.
/// <para>
/// Does NOT call SaveChanges — the caller controls the transaction boundary.
/// </para>
/// </summary>
public class CustomerMetricsService : ICustomerMetricsService
{
    private readonly AppDbContext           _db;
    private readonly ILifecycleStageService _lifecycle;

    public CustomerMetricsService(AppDbContext db, ILifecycleStageService lifecycle)
    {
        _db        = db;
        _lifecycle = lifecycle;
    }

    public async Task RecalculateAsync(Customer customer, CancellationToken ct = default)
    {
        // Cancelled orders do not count toward revenue or order totals
        var orders = await _db.Orders
            .Where(o => o.CustomerId == customer.Id && o.OrderStatus != OrderStatuses.Cancelled)
            .ToListAsync(ct);

        // Only completed and (partially/fully) refunded orders count as "real" orders
        customer.TotalOrders = orders.Count(o =>
            o.OrderStatus is OrderStatuses.Completed
                          or OrderStatuses.PartiallyRefunded
                          or OrderStatuses.FullyRefunded);

        customer.GrossRevenue   = orders.Sum(o => o.GrossTotal);
        customer.RefundedAmount = orders.Sum(o => o.RefundedTotal);
        customer.NetRevenue     = customer.GrossRevenue - customer.RefundedAmount;
        customer.FirstOrderAt   = orders.Count > 0 ? orders.Min(o => o.OrderedAt) : null;
        customer.LastOrderAt    = orders.Count > 0 ? orders.Max(o => o.OrderedAt) : null;
        customer.LifecycleStage = _lifecycle.Calculate(customer);
        customer.UpdatedAt      = DateTime.UtcNow;
    }
}
