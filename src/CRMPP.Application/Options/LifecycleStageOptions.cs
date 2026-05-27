namespace CRMPP.Application.Options;

public class LifecycleStageOptions
{
    public const string Section = "LifecycleStage";

    /// <summary>Minimum completed order count to qualify as VIP (by volume).</summary>
    public int VipMinOrders { get; set; } = 6;

    /// <summary>Minimum net revenue (EUR) to qualify as VIP (by spend).</summary>
    public decimal VipMinRevenue { get; set; } = 500m;

    /// <summary>Minimum completed orders to move from new_customer to repeat_customer.</summary>
    public int RepeatMinOrders { get; set; } = 2;

    /// <summary>Days since last order before a customer is flagged as at_risk.</summary>
    public int AtRiskDays { get; set; } = 180;
}
