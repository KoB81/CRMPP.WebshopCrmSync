namespace CRMPP.Domain.Entities;

/// <summary>
/// Per-customer lifetime value snapshot, recalculated after each sync run.
/// Feeds the customer metrics view in the dashboard.
/// </summary>
public class ReportingCustomerMetrics
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal NetRevenue { get; set; }
    public decimal? AverageOrderValue { get; set; }
    public DateTime? FirstOrderAt { get; set; }
    public DateTime? LastOrderAt { get; set; }

    /// <summary>Days between first and last order. Null if only one order.</summary>
    public int? CustomerLifetimeDays { get; set; }

    /// <summary>high_value | regular | at_risk | one_time | churned</summary>
    public string? CustomerSegment { get; set; }

    public DateTime CalculatedAt { get; set; }

    public Customer Customer { get; set; } = null!;
}
