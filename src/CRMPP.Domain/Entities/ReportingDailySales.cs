namespace CRMPP.Domain.Entities;

/// <summary>
/// Aggregated daily revenue and order metrics.
/// One row per calendar day, regenerated at the end of each sync run.
/// </summary>
public class ReportingDailySales
{
    public Guid Id { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal NetRevenue { get; set; }
    public int OrderCount { get; set; }
    public decimal? AverageOrderValue { get; set; }
    public int NewCustomers { get; set; }
    public int RepeatCustomers { get; set; }
    public DateTime GeneratedAt { get; set; }
}
