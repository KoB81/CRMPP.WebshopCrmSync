namespace CRMPP.Application.Reports;

/// <summary>Cohort breakdown: how many customers are one-time vs repeat vs VIP,
/// and average order/revenue stats for the repeat cohort.</summary>
public record RepeatCustomerMetricsDto(
    int      TotalCustomers,
    int      OneTimeCustomers,
    int      RepeatCustomers,
    int      VipCustomers,
    decimal  RepeatRate,
    decimal  AverageOrdersPerRepeatCustomer,
    decimal  AverageRevenuePerRepeatCustomer,
    DateTime GeneratedAt);
