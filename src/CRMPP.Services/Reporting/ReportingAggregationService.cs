using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CRMPP.Services.Reporting;

/// <summary>
/// Regenerates <c>reporting_daily_sales</c> and <c>reporting_customer_metrics</c> rows
/// for all records touched by a sync run.  Called at the end of each successful order sync.
/// Does NOT call SaveChanges — the caller's finally block persists all changes.
/// </summary>
public class ReportingAggregationService : IReportingAggregationService
{
    private readonly AppDbContext            _db;
    private readonly ReportingOptions        _opts;
    private readonly ILogger<ReportingAggregationService> _logger;

    public ReportingAggregationService(
        AppDbContext                      db,
        IOptions<ReportingOptions>        opts,
        ILogger<ReportingAggregationService> logger)
    {
        _db     = db;
        _opts   = opts.Value;
        _logger = logger;
    }

    public async Task RunAsync(Guid syncRunId, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Starting reporting aggregation for sync run {SyncRunId}", syncRunId);

        await AggregateDailySalesAsync(syncRunId, ct);
        await RefreshCustomerMetricsAsync(syncRunId, ct);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Daily sales
    // ─────────────────────────────────────────────────────────────────────────────────────

    private async Task AggregateDailySalesAsync(Guid syncRunId, CancellationToken ct)
    {
        // Get the UTC OrderedAt values of all orders imported in this sync run
        var syncRunOrderTimes = await _db.Orders
            .Where(o => o.SyncRunId == syncRunId)
            .Select(o => o.OrderedAt)
            .ToListAsync(ct);

        if (syncRunOrderTimes.Count == 0)
        {
            _logger.LogDebug(
                "No orders in sync run {SyncRunId} — skipping daily aggregation", syncRunId);
            return;
        }

        var tz = TimeZoneInfo.FindSystemTimeZoneById(_opts.BusinessTimeZone);

        // Convert to business dates and find the UTC span to bound the DB query
        var affectedDates = syncRunOrderTimes
            .Select(dt => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(dt, tz)))
            .Distinct()
            .ToList();

        var minUtc = TimeZoneInfo.ConvertTimeToUtc(
            affectedDates.Min().ToDateTime(TimeOnly.MinValue), tz);
        var maxUtc = TimeZoneInfo.ConvertTimeToUtc(
            affectedDates.Max().ToDateTime(TimeOnly.MaxValue), tz);

        // Load all non-cancelled orders in the UTC window — done in memory for timezone math
        var ordersInSpan = await _db.Orders
            .Where(o => o.OrderStatus != OrderStatuses.Cancelled
                     && o.OrderedAt >= minUtc && o.OrderedAt <= maxUtc)
            .Select(o => new
            {
                o.OrderedAt,
                o.GrossTotal,
                o.RefundedTotal,
                o.CustomerId,
            })
            .ToListAsync(ct);

        var ordersByDate = ordersInSpan
            .GroupBy(o => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(o.OrderedAt, tz)));

        foreach (var group in ordersByDate)
        {
            var date      = group.Key;
            var gross     = group.Sum(o => o.GrossTotal);
            var refunded  = group.Sum(o => o.RefundedTotal);
            var net       = gross - refunded;
            var count     = group.Count();
            var avg       = count > 0 ? gross / count : (decimal?)null;

            // New / repeat customers for this business date (in-memory after loading customer data)
            var customerIds = group
                .Where(o => o.CustomerId.HasValue)
                .Select(o => o.CustomerId!.Value)
                .Distinct()
                .ToList();

            var customerData = await _db.Customers
                .Where(c => customerIds.Contains(c.Id))
                .Select(c => new { c.Id, c.FirstOrderAt, c.TotalOrders })
                .ToListAsync(ct);

            var newCustomerCount = customerData
                .Count(c => c.FirstOrderAt.HasValue
                         && DateOnly.FromDateTime(
                                TimeZoneInfo.ConvertTimeFromUtc(c.FirstOrderAt.Value, tz)) == date);

            var repeatCustomerCount = customerData.Count(c => c.TotalOrders > 1);

            // Upsert
            var existing = await _db.ReportingDailySales
                .FirstOrDefaultAsync(r => r.ReportDate == date, ct);

            if (existing is null)
            {
                _db.ReportingDailySales.Add(new ReportingDailySales
                {
                    Id                = Guid.NewGuid(),
                    ReportDate        = date,
                    GrossRevenue      = gross,
                    RefundedAmount    = refunded,
                    NetRevenue        = net,
                    OrderCount        = count,
                    AverageOrderValue = avg,
                    NewCustomers      = newCustomerCount,
                    RepeatCustomers   = repeatCustomerCount,
                    GeneratedAt       = DateTime.UtcNow,
                });
            }
            else
            {
                existing.GrossRevenue      = gross;
                existing.RefundedAmount    = refunded;
                existing.NetRevenue        = net;
                existing.OrderCount        = count;
                existing.AverageOrderValue = avg;
                existing.NewCustomers      = newCustomerCount;
                existing.RepeatCustomers   = repeatCustomerCount;
                existing.GeneratedAt       = DateTime.UtcNow;
            }
        }

        _logger.LogDebug(
            "Daily aggregation complete — {Count} date(s) regenerated for sync run {SyncRunId}",
            affectedDates.Count, syncRunId);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Customer metrics snapshots
    // ─────────────────────────────────────────────────────────────────────────────────────

    private async Task RefreshCustomerMetricsAsync(Guid syncRunId, CancellationToken ct)
    {
        var touchedCustomerIds = await _db.Orders
            .Where(o => o.SyncRunId == syncRunId && o.CustomerId != null)
            .Select(o => o.CustomerId!.Value)
            .Distinct()
            .ToListAsync(ct);

        if (touchedCustomerIds.Count == 0)
        {
            _logger.LogDebug(
                "No customers touched in sync run {SyncRunId} — skipping metrics snapshots",
                syncRunId);
            return;
        }

        var customers = await _db.Customers
            .Where(c => touchedCustomerIds.Contains(c.Id))
            .ToListAsync(ct);

        foreach (var customer in customers)
        {
            var segment      = DetermineSegment(customer);
            var lifetimeDays = customer.FirstOrderAt.HasValue
                               && customer.LastOrderAt.HasValue
                               && customer.LastOrderAt.Value != customer.FirstOrderAt.Value
                ? (int)(customer.LastOrderAt.Value - customer.FirstOrderAt.Value).TotalDays
                : (int?)null;
            var avg = customer.TotalOrders > 0
                ? customer.NetRevenue / customer.TotalOrders
                : (decimal?)null;

            var existing = await _db.ReportingCustomerMetrics
                .FirstOrDefaultAsync(r => r.CustomerId == customer.Id, ct);

            if (existing is null)
            {
                _db.ReportingCustomerMetrics.Add(new ReportingCustomerMetrics
                {
                    Id                   = Guid.NewGuid(),
                    CustomerId           = customer.Id,
                    TotalOrders          = customer.TotalOrders,
                    TotalRevenue         = customer.GrossRevenue,
                    RefundedAmount       = customer.RefundedAmount,
                    NetRevenue           = customer.NetRevenue,
                    AverageOrderValue    = avg,
                    FirstOrderAt         = customer.FirstOrderAt,
                    LastOrderAt          = customer.LastOrderAt,
                    CustomerLifetimeDays = lifetimeDays,
                    CustomerSegment      = segment,
                    CalculatedAt         = DateTime.UtcNow,
                });
            }
            else
            {
                existing.TotalOrders          = customer.TotalOrders;
                existing.TotalRevenue         = customer.GrossRevenue;
                existing.RefundedAmount       = customer.RefundedAmount;
                existing.NetRevenue           = customer.NetRevenue;
                existing.AverageOrderValue    = avg;
                existing.FirstOrderAt         = customer.FirstOrderAt;
                existing.LastOrderAt          = customer.LastOrderAt;
                existing.CustomerLifetimeDays = lifetimeDays;
                existing.CustomerSegment      = segment;
                existing.CalculatedAt         = DateTime.UtcNow;
            }
        }

        _logger.LogDebug(
            "Customer metrics snapshots updated for {Count} customer(s) in sync run {SyncRunId}",
            customers.Count, syncRunId);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Segment classification
    // ─────────────────────────────────────────────────────────────────────────────────────

    private string DetermineSegment(Customer customer)
    {
        // Priority chain — first matching condition wins

        if (customer.GrossRevenue > 0
            && customer.RefundedAmount / customer.GrossRevenue >= _opts.RefundHeavyThresholdPct)
            return CustomerSegments.RefundHeavy;

        var daysSinceLast = customer.LastOrderAt.HasValue
            ? (DateTime.UtcNow - customer.LastOrderAt.Value).TotalDays
            : double.MaxValue;

        if (daysSinceLast > _opts.InactiveDays)
            return CustomerSegments.Inactive;

        if (customer.TotalOrders >= _opts.HighValueMinOrders
            || customer.NetRevenue >= _opts.HighValueMinRevenue)
            return CustomerSegments.HighValue;

        if (customer.TotalOrders >= 2)
            return CustomerSegments.Repeat;

        return CustomerSegments.OneTime;
    }
}
