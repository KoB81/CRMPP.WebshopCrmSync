using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using CRMPP.Application.Reports;
using CRMPP.Domain;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CRMPP.Services.Reporting;

/// <summary>
/// Reads from <c>reporting_customer_metrics</c> (for lifetime value snapshots)
/// and the live <c>customers</c> table (for lifecycle distribution and cohort stats).
/// </summary>
public class CustomerMetricsReportService : ICustomerMetricsReportService
{
    private readonly AppDbContext     _db;
    private readonly ReportingOptions _opts;

    public CustomerMetricsReportService(AppDbContext db, IOptions<ReportingOptions> opts)
    {
        _db   = db;
        _opts = opts.Value;
    }

    public async Task<IReadOnlyList<CustomerMetricsSnapshotDto>> GetAllAsync(
        CancellationToken ct = default)
    {
        return await _db.ReportingCustomerMetrics
            .Include(r => r.Customer)
            .OrderByDescending(r => r.NetRevenue)
            .Select(r => new CustomerMetricsSnapshotDto(
                r.CustomerId,
                r.Customer.FullName,
                r.Customer.PrimaryEmail,
                r.TotalOrders,
                r.TotalRevenue,
                r.RefundedAmount,
                r.NetRevenue,
                r.AverageOrderValue,
                r.FirstOrderAt,
                r.LastOrderAt,
                r.CustomerLifetimeDays,
                r.CustomerSegment,
                r.CalculatedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TopCustomerDto>> GetTopAsync(
        int count, CancellationToken ct = default)
    {
        return await _db.ReportingCustomerMetrics
            .Include(r => r.Customer)
            .OrderByDescending(r => r.NetRevenue)
            .Take(count)
            .Select(r => new TopCustomerDto(
                r.CustomerId,
                r.Customer.FullName,
                r.Customer.PrimaryEmail,
                r.TotalOrders,
                r.NetRevenue,
                r.CustomerSegment,
                r.Customer.LifecycleStage))
            .ToListAsync(ct);
    }

    public async Task<LifecycleDistributionDto> GetLifecycleDistributionAsync(
        CancellationToken ct = default)
    {
        // Query the live customers table so the distribution reflects the current state
        var stageCounts = await _db.Customers
            .Where(c => c.IsActive)
            .GroupBy(c => c.LifecycleStage)
            .Select(g => new { Stage = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var total = stageCounts.Sum(s => s.Count);

        var stages = stageCounts
            .OrderBy(s => s.Stage)
            .Select(s => new LifecycleStageCountDto(
                s.Stage,
                s.Count,
                total > 0 ? Math.Round((decimal)s.Count / total * 100, 1) : 0m))
            .ToList();

        return new LifecycleDistributionDto(stages, total, DateTime.UtcNow);
    }

    public async Task<RepeatCustomerMetricsDto> GetRepeatMetricsAsync(
        CancellationToken ct = default)
    {
        var customers = await _db.Customers
            .Where(c => c.IsActive)
            .Select(c => new { c.TotalOrders, c.LifecycleStage, c.NetRevenue })
            .ToListAsync(ct);

        var total      = customers.Count;
        var oneTime    = customers.Count(c => c.TotalOrders == 1);
        var vip        = customers.Count(c => c.LifecycleStage == LifecycleStages.VipCustomer);
        // Repeat = 2+ orders, not yet classified as VIP by lifecycle stage
        var repeat     = customers.Count(c => c.TotalOrders >= 2
                                           && c.LifecycleStage != LifecycleStages.VipCustomer);

        var repeatRate = total > 0 ? Math.Round((decimal)(repeat + vip) / total, 4) : 0m;

        // Averages over the repeat + VIP cohort (TotalOrders >= 2)
        var repeatCohort = customers.Where(c => c.TotalOrders >= 2).ToList();
        var avgOrders    = repeatCohort.Count > 0
            ? Math.Round((decimal)repeatCohort.Sum(c => c.TotalOrders) / repeatCohort.Count, 1)
            : 0m;
        var avgRevenue   = repeatCohort.Count > 0
            ? Math.Round(repeatCohort.Sum(c => c.NetRevenue) / repeatCohort.Count, 2)
            : 0m;

        return new RepeatCustomerMetricsDto(
            total, oneTime, repeat, vip,
            repeatRate, avgOrders, avgRevenue,
            DateTime.UtcNow);
    }
}
