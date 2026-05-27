using CRMPP.Application.Reports;

namespace CRMPP.Application.Interfaces;

/// <summary>
/// Read-only queries over the <c>reporting_daily_sales</c> table.
/// Monthly data is derived by aggregating daily rows in memory.
/// </summary>
public interface IDailySalesReportService
{
    /// <summary>Returns one row per calendar day within the inclusive date range, ordered by date.</summary>
    Task<IReadOnlyList<DailySalesReportDto>> GetDailyAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>Returns up to 12 monthly rollup rows for the given year, ordered by month.</summary>
    Task<IReadOnlyList<MonthlyRevenueReportDto>> GetMonthlyAsync(
        int year, CancellationToken ct = default);
}
