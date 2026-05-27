namespace CRMPP.Application.Options;

public class ReportingOptions
{
    public const string Section = "Reporting";

    /// <summary>IANA timezone name used to bucket UTC order timestamps into business dates.
    /// Use IANA names ("Europe/Budapest") — NOT Windows names — for Docker/Linux compatibility.</summary>
    public string BusinessTimeZone { get; set; } = "Europe/Budapest";

    /// <summary>Default number of customers returned by the top-customers endpoint.</summary>
    public int TopCustomerCount { get; set; } = 10;

    // ── Customer segment thresholds ────────────────────────────────────────────────────────

    /// <summary>Minimum order count to qualify for the high_value_customer segment.</summary>
    public int HighValueMinOrders { get; set; } = 5;

    /// <summary>Minimum net revenue to qualify for the high_value_customer segment.</summary>
    public decimal HighValueMinRevenue { get; set; } = 300m;

    /// <summary>Refunded / GrossRevenue ratio at or above which a customer is tagged refund_heavy_customer.</summary>
    public decimal RefundHeavyThresholdPct { get; set; } = 0.30m;

    /// <summary>Days since last order at or above which a customer is tagged inactive_customer.</summary>
    public int InactiveDays { get; set; } = 365;
}
