namespace CRMPP.Application.Reports;

/// <summary>Aggregated sales metrics for a single calendar day (business timezone).</summary>
public record DailySalesReportDto(
    DateOnly ReportDate,
    decimal  GrossRevenue,
    decimal  RefundedAmount,
    decimal  NetRevenue,
    int      OrderCount,
    decimal? AverageOrderValue,
    int      NewCustomers,
    int      RepeatCustomers,
    DateTime GeneratedAt);
