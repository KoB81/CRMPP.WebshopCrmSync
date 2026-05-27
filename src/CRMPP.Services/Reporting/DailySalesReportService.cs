using CRMPP.Application.Interfaces;
using CRMPP.Application.Reports;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Services.Reporting;

/// <summary>
/// Reads from <c>reporting_daily_sales</c>.
/// Monthly data is aggregated in memory from daily rows (at most 365 rows — fine for SMB scale).
/// </summary>
public class DailySalesReportService : IDailySalesReportService
{
    private readonly AppDbContext _db;

    public DailySalesReportService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<DailySalesReportDto>> GetDailyAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        return await _db.ReportingDailySales
            .Where(r => r.ReportDate >= from && r.ReportDate <= to)
            .OrderBy(r => r.ReportDate)
            .Select(r => new DailySalesReportDto(
                r.ReportDate,
                r.GrossRevenue,
                r.RefundedAmount,
                r.NetRevenue,
                r.OrderCount,
                r.AverageOrderValue,
                r.NewCustomers,
                r.RepeatCustomers,
                r.GeneratedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MonthlyRevenueReportDto>> GetMonthlyAsync(
        int year, CancellationToken ct = default)
    {
        // Load the year's daily rows, then roll up in memory
        var rows = await _db.ReportingDailySales
            .Where(r => r.ReportDate.Year == year)
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.ReportDate.Month)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var totalOrders = g.Sum(r => r.OrderCount);
                var grossRev    = g.Sum(r => r.GrossRevenue);
                return new MonthlyRevenueReportDto(
                    year,
                    g.Key,
                    grossRev,
                    g.Sum(r => r.RefundedAmount),
                    g.Sum(r => r.NetRevenue),
                    totalOrders,
                    totalOrders > 0 ? grossRev / totalOrders : null,
                    g.Sum(r => r.NewCustomers),
                    g.Sum(r => r.RepeatCustomers));
            })
            .ToList();
    }
}
