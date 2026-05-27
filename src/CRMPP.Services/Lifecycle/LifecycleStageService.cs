using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using Microsoft.Extensions.Options;

namespace CRMPP.Services.Lifecycle;

/// <summary>
/// Calculates the lifecycle stage for a customer based on their order history and revenue.
/// Thresholds are configurable via <see cref="LifecycleStageOptions"/>.
/// <para>
/// Evaluation order (first matching rule wins):
/// <list type="number">
///   <item>No orders → <c>lead</c></item>
///   <item>Last order too long ago → <c>at_risk</c> (overrides VIP/repeat for lapsed customers)</item>
///   <item>Orders ≥ VipMinOrders OR net revenue ≥ VipMinRevenue → <c>vip_customer</c></item>
///   <item>Orders ≥ RepeatMinOrders → <c>repeat_customer</c></item>
///   <item>Otherwise → <c>new_customer</c></item>
/// </list>
/// </para>
/// </summary>
public class LifecycleStageService : ILifecycleStageService
{
    private readonly LifecycleStageOptions _opts;

    public LifecycleStageService(IOptions<LifecycleStageOptions> opts)
        => _opts = opts.Value;

    public string Calculate(Customer customer)
    {
        if (customer.TotalOrders == 0)
            return LifecycleStages.Lead;

        var daysSinceLast = customer.LastOrderAt.HasValue
            ? (DateTime.UtcNow - customer.LastOrderAt.Value).TotalDays
            : double.MaxValue;

        // at_risk is checked first so it overrides VIP/repeat for lapsed customers
        if (daysSinceLast > _opts.AtRiskDays)
            return LifecycleStages.AtRisk;

        if (customer.TotalOrders >= _opts.VipMinOrders || customer.NetRevenue >= _opts.VipMinRevenue)
            return LifecycleStages.VipCustomer;

        if (customer.TotalOrders >= _opts.RepeatMinOrders)
            return LifecycleStages.RepeatCustomer;

        return LifecycleStages.NewCustomer;
    }
}
