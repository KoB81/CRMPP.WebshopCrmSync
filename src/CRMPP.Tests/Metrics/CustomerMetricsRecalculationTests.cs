using FluentAssertions;
using CRMPP.Application.Options;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Services.Lifecycle;
using Microsoft.Extensions.Options;

namespace CRMPP.Tests.Metrics;

/// <summary>
/// Unit tests for lifecycle stage calculations as they apply to customer metrics.
/// These test the <see cref="LifecycleStageService"/> in combination with realistic
/// customer state, mirroring the behaviour of <c>CustomerMetricsService.RecalculateAsync</c>.
/// </summary>
public class CustomerMetricsRecalculationTests
{
    private static LifecycleStageService DefaultService() => new(Options.Create(new LifecycleStageOptions
    {
        VipMinOrders    = 6,
        VipMinRevenue   = 500m,
        RepeatMinOrders = 2,
        AtRiskDays      = 180,
    }));

    // ── Lead: customer exists but has never completed an order ───────────────────────────
    [Fact]
    public void Lifecycle_AfterZeroOrders_IsLead()
    {
        var customer = new Customer { TotalOrders = 0, NetRevenue = 0m };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.Lead);
    }

    // ── NewCustomer: first completed order ────────────────────────────────────────────────
    [Fact]
    public void Lifecycle_AfterFirstOrder_IsNewCustomer()
    {
        var customer = new Customer
        {
            TotalOrders = 1,
            NetRevenue  = 80m,
            LastOrderAt = DateTime.UtcNow.AddDays(-5),
        };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.NewCustomer);
    }

    // ── RepeatCustomer: second order ──────────────────────────────────────────────────────
    [Fact]
    public void Lifecycle_AfterSecondOrder_IsRepeatCustomer()
    {
        var customer = new Customer
        {
            TotalOrders = 2,
            NetRevenue  = 160m,
            LastOrderAt = DateTime.UtcNow.AddDays(-20),
        };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
    }

    // ── VipCustomer: 6+ orders ────────────────────────────────────────────────────────────
    [Fact]
    public void Lifecycle_AfterSixOrMoreOrders_IsVip()
    {
        var customer = new Customer
        {
            TotalOrders = 6,
            NetRevenue  = 450m,
            LastOrderAt = DateTime.UtcNow.AddDays(-15),
        };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    // ── VipCustomer: high revenue, fewer orders ───────────────────────────────────────────
    [Fact]
    public void Lifecycle_HighRevenueWithFewerOrders_IsVip()
    {
        var customer = new Customer
        {
            TotalOrders = 3,
            NetRevenue  = 750m,           // above VipMinRevenue = 500
            LastOrderAt = DateTime.UtcNow.AddDays(-15),
        };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    // ── AtRisk: lapsed regardless of history ─────────────────────────────────────────────
    [Fact]
    public void Lifecycle_LapsedCustomer_IsAtRisk()
    {
        var customer = new Customer
        {
            TotalOrders = 5,
            NetRevenue  = 400m,
            LastOrderAt = DateTime.UtcNow.AddDays(-190),
        };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.AtRisk);
    }

    // ── Refunds reduce NetRevenue below VIP threshold ─────────────────────────────────────
    [Fact]
    public void Lifecycle_AfterLargeRefund_DropsFromVipToRepeat()
    {
        // Customer had high revenue but refunds brought it under VipMinRevenue
        var customer = new Customer
        {
            TotalOrders    = 3,
            GrossRevenue   = 1000m,
            RefundedAmount = 700m,
            NetRevenue     = 300m,        // below VipMinRevenue = 500
            LastOrderAt    = DateTime.UtcNow.AddDays(-10),
        };
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
    }

    // ── Metric consistency: TotalOrders + NetRevenue → VIP ───────────────────────────────
    [Fact]
    public void Lifecycle_HighOrderCount_DoesNotRequireHighRevenue_ForVip()
    {
        var customer = new Customer
        {
            TotalOrders = 8,
            NetRevenue  = 0m,             // revenue can be zero (e.g. all refunded)
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        // Order count alone pushes to VIP
        DefaultService().Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }
}
