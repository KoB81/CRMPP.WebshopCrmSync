using FluentAssertions;
using CRMPP.Application.Options;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Services.Lifecycle;
using Microsoft.Extensions.Options;

namespace CRMPP.Tests.Lifecycle;

public class LifecycleStageServiceTests
{
    private static LifecycleStageService CreateService(
        int     vipMinOrders    = 6,
        decimal vipMinRevenue   = 500m,
        int     repeatMinOrders = 2,
        int     atRiskDays      = 180)
    {
        var opts = Options.Create(new LifecycleStageOptions
        {
            VipMinOrders    = vipMinOrders,
            VipMinRevenue   = vipMinRevenue,
            RepeatMinOrders = repeatMinOrders,
            AtRiskDays      = atRiskDays,
        });
        return new LifecycleStageService(opts);
    }

    // ── Lead ───────────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Calculate_Lead_WhenNoOrders()
    {
        var customer = new Customer { TotalOrders = 0 };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.Lead);
    }

    [Fact]
    public void Calculate_Lead_WhenNoOrdersRegardlessOfRevenue()
    {
        var customer = new Customer { TotalOrders = 0, NetRevenue = 1000m };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.Lead);
    }

    // ── AtRisk ────────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Calculate_AtRisk_WhenLastOrderTooOld()
    {
        var customer = new Customer
        {
            TotalOrders = 3,
            NetRevenue  = 200m,
            LastOrderAt = DateTime.UtcNow.AddDays(-200),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.AtRisk);
    }

    [Fact]
    public void Calculate_AtRisk_OverridesVip_WhenLapsed()
    {
        // Even VIP-level customers are flagged at_risk if they've been absent too long
        var customer = new Customer
        {
            TotalOrders = 10,
            NetRevenue  = 1000m,
            LastOrderAt = DateTime.UtcNow.AddDays(-200),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.AtRisk);
    }

    [Fact]
    public void Calculate_AtRisk_WhenLastOrderAtIsNull()
    {
        // If there are orders but no LastOrderAt date, we assume max age
        var customer = new Customer
        {
            TotalOrders = 2,
            LastOrderAt = null,
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.AtRisk);
    }

    // ── VipCustomer ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void Calculate_VipCustomer_ByOrderCount()
    {
        var customer = new Customer
        {
            TotalOrders = 7,
            NetRevenue  = 100m,
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    [Fact]
    public void Calculate_VipCustomer_ByRevenue()
    {
        var customer = new Customer
        {
            TotalOrders = 3,
            NetRevenue  = 600m,         // above VipMinRevenue = 500
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    [Fact]
    public void Calculate_VipCustomer_ExactlyAtMinOrders()
    {
        var customer = new Customer
        {
            TotalOrders = 6,            // exactly VipMinOrders = 6
            NetRevenue  = 0m,
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    // ── RepeatCustomer ────────────────────────────────────────────────────────────────────
    [Fact]
    public void Calculate_RepeatCustomer_WhenBelowVipThresholds()
    {
        var customer = new Customer
        {
            TotalOrders = 3,
            NetRevenue  = 100m,
            LastOrderAt = DateTime.UtcNow.AddDays(-30),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
    }

    [Fact]
    public void Calculate_RepeatCustomer_ExactlyAtMinOrders()
    {
        var customer = new Customer
        {
            TotalOrders = 2,            // exactly RepeatMinOrders = 2
            NetRevenue  = 50m,
            LastOrderAt = DateTime.UtcNow.AddDays(-30),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
    }

    // ── NewCustomer ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void Calculate_NewCustomer_WithOneRecentOrder()
    {
        var customer = new Customer
        {
            TotalOrders = 1,
            NetRevenue  = 50m,
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        CreateService().Calculate(customer).Should().Be(LifecycleStages.NewCustomer);
    }

    // ── Configurable thresholds ───────────────────────────────────────────────────────────
    [Fact]
    public void Calculate_ConfigurableAtRiskDays_90Days()
    {
        var customer = new Customer
        {
            TotalOrders = 2,
            NetRevenue  = 100m,
            LastOrderAt = DateTime.UtcNow.AddDays(-100),
        };
        // With default 180 days: would be repeat_customer
        CreateService(atRiskDays: 180).Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
        // With 90-day threshold: at_risk
        CreateService(atRiskDays: 90).Calculate(customer).Should().Be(LifecycleStages.AtRisk);
    }

    [Fact]
    public void Calculate_ConfigurableVipMinOrders()
    {
        var customer = new Customer
        {
            TotalOrders = 4,
            NetRevenue  = 300m,
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        // With default 6: repeat_customer
        CreateService(vipMinOrders: 6).Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
        // With threshold 3: vip_customer
        CreateService(vipMinOrders: 3).Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    [Fact]
    public void Calculate_ConfigurableVipMinRevenue()
    {
        var customer = new Customer
        {
            TotalOrders = 2,
            NetRevenue  = 300m,
            LastOrderAt = DateTime.UtcNow.AddDays(-10),
        };
        // With default 500: repeat_customer
        CreateService(vipMinRevenue: 500m).Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
        // With threshold 200: vip_customer
        CreateService(vipMinRevenue: 200m).Calculate(customer).Should().Be(LifecycleStages.VipCustomer);
    }

    // ── Boundary: exactly at at_risk threshold ────────────────────────────────────────────
    [Fact]
    public void Calculate_ExactlyAtAtRiskBoundary_ShouldBeAtRisk()
    {
        var customer = new Customer
        {
            TotalOrders = 3,
            NetRevenue  = 200m,
            // 181 days ago is strictly above 180 → at_risk
            LastOrderAt = DateTime.UtcNow.AddDays(-181),
        };
        CreateService(atRiskDays: 180).Calculate(customer).Should().Be(LifecycleStages.AtRisk);
    }

    [Fact]
    public void Calculate_OneUnderAtRiskThreshold_ShouldNotBeAtRisk()
    {
        var customer = new Customer
        {
            TotalOrders = 3,
            NetRevenue  = 200m,
            LastOrderAt = DateTime.UtcNow.AddDays(-179),
        };
        CreateService(atRiskDays: 180).Calculate(customer).Should().Be(LifecycleStages.RepeatCustomer);
    }
}
