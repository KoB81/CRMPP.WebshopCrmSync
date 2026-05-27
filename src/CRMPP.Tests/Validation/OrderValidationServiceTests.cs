using FluentAssertions;
using CRMPP.Application.Sync.Dtos;
using CRMPP.Domain;
using CRMPP.Services.Validation;

namespace CRMPP.Tests.Validation;

public class OrderValidationServiceTests
{
    private static readonly OrderValidationService Svc = new();

    private static WebshopOrderDto ValidOrder() => new(
        OrderId:          "ORD-001",
        CustomerId:       "CUST-001",
        CustomerEmail:    "test@example.com",
        CustomerFirstName: "John",
        CustomerLastName:  "Doe",
        CustomerPhone:    "+36201234567",
        CustomerCountry:  "HU",
        CustomerCity:     "Budapest",
        CustomerPostalCode: "1051",
        Status:           OrderStatuses.Completed,
        Currency:         "HUF",
        SubtotalAmount:   10000m,
        ShippingAmount:   0m,
        DiscountAmount:   0m,
        TaxAmount:        2700m,
        GrossTotal:       10000m,
        RefundedTotal:    0m,
        NetTotal:         10000m,
        PaymentProvider:  "stripe",
        PaymentReference: "ch_123",
        LineItems:        new[] { new WebshopLineItemDto("SKU-1", "Product", 1, 10000m, 0.27m, 10000m) },
        OrderedAt:        DateTime.UtcNow.AddDays(-1),
        UpdatedAt:        DateTime.UtcNow.AddDays(-1));

    // ── Valid order passes cleanly ─────────────────────────────────────────────────────────
    [Fact]
    public void Validate_ValidOrder_ShouldBeValid()
    {
        var result = Svc.Validate(ValidOrder());

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    // ── Critical: missing OrderId ──────────────────────────────────────────────────────────
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_MissingOrderId_ShouldFail(string? orderId)
    {
        var order  = ValidOrder() with { OrderId = orderId! };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Contains("OrderId"));
    }

    // ── Critical: missing email ────────────────────────────────────────────────────────────
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_MissingEmail_ShouldFail(string? email)
    {
        var order  = ValidOrder() with { CustomerEmail = email! };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Contains("email"));
    }

    // ── Critical: missing OrderedAt ───────────────────────────────────────────────────────
    [Fact]
    public void Validate_MissingOrderedAt_ShouldFail()
    {
        var order  = ValidOrder() with { OrderedAt = default };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Contains("OrderedAt"));
    }

    // ── Critical: zero gross on completed order ────────────────────────────────────────────
    [Theory]
    [InlineData(OrderStatuses.Completed)]
    [InlineData(OrderStatuses.PartiallyRefunded)]
    public void Validate_ZeroGrossTotal_OnCompletedOrder_ShouldFail(string status)
    {
        var order = ValidOrder() with
        {
            Status     = status,
            GrossTotal = 0m,
        };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Contains("GrossTotal"));
    }

    [Fact]
    public void Validate_ZeroGrossTotal_OnPendingOrder_ShouldNotFail()
    {
        // Pending orders can legitimately have zero gross (pre-payment)
        var order = ValidOrder() with
        {
            Status     = OrderStatuses.Pending,
            GrossTotal = 0m,
        };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeTrue();
    }

    // ── Non-critical warning: missing phone ───────────────────────────────────────────────
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingPhone_ShouldWarnButBeValid(string? phone)
    {
        var order  = ValidOrder() with { CustomerPhone = phone };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e.Contains("Phone"));
    }

    // ── Non-critical warning: no line items ───────────────────────────────────────────────
    [Fact]
    public void Validate_NoLineItems_ShouldWarnButBeValid()
    {
        var order  = ValidOrder() with { LineItems = Array.Empty<WebshopLineItemDto>() };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e.Contains("line items"));
    }

    // ── Non-critical warning: unknown currency ────────────────────────────────────────────
    [Fact]
    public void Validate_UnknownCurrency_ShouldWarnButBeValid()
    {
        var order  = ValidOrder() with { Currency = "XYZ" };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e.Contains("XYZ"));
    }

    [Theory]
    [InlineData("HUF")]
    [InlineData("EUR")]
    [InlineData("USD")]
    [InlineData("GBP")]
    public void Validate_KnownCurrency_ShouldNotWarn(string currency)
    {
        var order  = ValidOrder() with { Currency = currency };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().NotContain(e => e.Contains("currency"));
    }

    // ── Multiple critical failures accumulate ─────────────────────────────────────────────
    [Fact]
    public void Validate_MultipleCriticalFailures_ShouldReportAll()
    {
        var order = ValidOrder() with
        {
            OrderId       = "",
            CustomerEmail = "",
            OrderedAt     = default,
        };
        var result = Svc.Validate(order);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCountGreaterThanOrEqualTo(3);
    }
}
