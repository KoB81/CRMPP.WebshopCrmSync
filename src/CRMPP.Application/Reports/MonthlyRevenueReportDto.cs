namespace CRMPP.Application.Reports;

/// <summary>Revenue and order aggregates rolled up to a single calendar month.
/// Derived from daily sales rows — no separate monthly table.</summary>
public record MonthlyRevenueReportDto(
    int      Year,
    int      Month,
    decimal  GrossRevenue,
    decimal  RefundedAmount,
    decimal  NetRevenue,
    int      OrderCount,
    decimal? AverageOrderValue,
    int      NewCustomers,
    int      RepeatCustomers);
