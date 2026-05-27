namespace CRMPP.Domain;

/// <summary>
/// Valid values for <c>Customer.LifecycleStage</c>.
/// Stored as TEXT in the database — use these constants everywhere
/// instead of magic strings.
/// </summary>
public static class LifecycleStages
{
    // ── Phase 5 stage names ───────────────────────────────────────────────────────────────

    /// <summary>Customer exists but has no completed paid orders.</summary>
    public const string Lead = "lead";

    /// <summary>Exactly 1 completed paid order.</summary>
    public const string NewCustomer = "new_customer";

    /// <summary>2+ completed paid orders, not yet VIP, not lapsed.</summary>
    public const string RepeatCustomer = "repeat_customer";

    /// <summary>High-value customer: meets VipMinOrders or VipMinRevenue threshold.</summary>
    public const string VipCustomer = "vip_customer";

    /// <summary>Had orders but last order is older than AtRiskDays. Overrides VIP/Repeat.</summary>
    public const string AtRisk = "at_risk";

    // ── Phase 4 names — kept for DB migration compatibility ──────────────────────────────
    // Run the following SQL after deploying this version:
    //   UPDATE customers SET lifecycle_stage = 'new_customer'    WHERE lifecycle_stage = 'first_time_buyer';
    //   UPDATE customers SET lifecycle_stage = 'repeat_customer' WHERE lifecycle_stage = 'active';
    //   UPDATE customers SET lifecycle_stage = 'vip_customer'    WHERE lifecycle_stage = 'loyal';
    //   UPDATE customers SET lifecycle_stage = 'at_risk'         WHERE lifecycle_stage = 'churned';
    // Then remove these obsolete constants.

    [Obsolete("Use NewCustomer. Run DB migration: UPDATE customers SET lifecycle_stage = 'new_customer' WHERE lifecycle_stage = 'first_time_buyer'")]
    public const string FirstTimeBuyer = "first_time_buyer";

    [Obsolete("Use RepeatCustomer. Run DB migration: UPDATE customers SET lifecycle_stage = 'repeat_customer' WHERE lifecycle_stage = 'active'")]
    public const string Active = "active";

    [Obsolete("Use VipCustomer. Run DB migration: UPDATE customers SET lifecycle_stage = 'vip_customer' WHERE lifecycle_stage = 'loyal'")]
    public const string Loyal = "loyal";

    [Obsolete("Replaced by AtRisk. Run DB migration: UPDATE customers SET lifecycle_stage = 'at_risk' WHERE lifecycle_stage = 'churned'")]
    public const string Churned = "churned";
}
