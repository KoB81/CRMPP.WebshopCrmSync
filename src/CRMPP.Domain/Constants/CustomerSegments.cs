namespace CRMPP.Domain;

/// <summary>
/// Valid values for <c>ReportingCustomerMetrics.CustomerSegment</c>.
/// Assigned via a priority chain in <c>ReportingAggregationService</c>:
/// refund_heavy → inactive → high_value → repeat → one_time.
/// </summary>
public static class CustomerSegments
{
    /// <summary>Customer has refunded more than the configured threshold % of gross revenue.</summary>
    public const string RefundHeavy = "refund_heavy_customer";

    /// <summary>Customer has not placed an order within the configured inactive window.</summary>
    public const string Inactive = "inactive_customer";

    /// <summary>High order count or high net revenue — above configured thresholds.</summary>
    public const string HighValue = "high_value_customer";

    /// <summary>2+ orders, not yet high-value, not inactive.</summary>
    public const string Repeat = "repeat_customer";

    /// <summary>Exactly 1 order.</summary>
    public const string OneTime = "one_time_customer";
}
