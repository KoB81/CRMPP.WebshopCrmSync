namespace CRMPP.Application.Reports;

/// <summary>Per-customer lifetime value snapshot from the reporting_customer_metrics table.</summary>
public record CustomerMetricsSnapshotDto(
    Guid      CustomerId,
    string?   CustomerName,
    string?   Email,
    int       TotalOrders,
    decimal   TotalRevenue,
    decimal   RefundedAmount,
    decimal   NetRevenue,
    decimal?  AverageOrderValue,
    DateTime? FirstOrderAt,
    DateTime? LastOrderAt,
    int?      CustomerLifetimeDays,
    string?   CustomerSegment,
    DateTime  CalculatedAt);
