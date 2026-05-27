using CRMPP.Application.Interfaces;
using CRMPP.Application.Sync.Dtos;
using CRMPP.Application.Validation;
using CRMPP.Domain;

namespace CRMPP.Services.Validation;

/// <summary>
/// Validates an incoming <see cref="WebshopOrderDto"/> before it enters the sync pipeline.
/// Pure — no database access.
/// <para>
/// <b>Critical failures</b> (<c>IsValid = false</c>) cause the record to be skipped entirely
/// and a <c>SyncFailure</c> to be recorded by the caller.
/// </para>
/// <para>
/// <b>Non-critical warnings</b> are included in <c>Errors</c> but do not block processing;
/// the caller should log them at DEBUG level.
/// </para>
/// </summary>
public class OrderValidationService : IOrderValidationService
{
    private static readonly HashSet<string> KnownCurrencies =
        new(StringComparer.OrdinalIgnoreCase) { "HUF", "EUR", "USD", "GBP", "CHF", "CZK", "PLN", "RON" };

    public OrderValidationResult Validate(WebshopOrderDto order)
    {
        var errors  = new List<string>();
        var isValid = true;

        // ── Critical failures ─────────────────────────────────────────────────────────────

        if (string.IsNullOrWhiteSpace(order.OrderId))
        {
            errors.Add("Missing OrderId");
            isValid = false;
        }

        if (string.IsNullOrWhiteSpace(order.CustomerEmail))
        {
            errors.Add("Missing CustomerEmail");
            isValid = false;
        }

        if (order.OrderedAt == default)
        {
            errors.Add("Missing OrderedAt");
            isValid = false;
        }

        if (order.GrossTotal <= 0
            && order.Status is OrderStatuses.Completed or OrderStatuses.PartiallyRefunded)
        {
            errors.Add($"GrossTotal is {order.GrossTotal:F2} on a {order.Status} order");
            isValid = false;
        }

        // ── Non-critical warnings ─────────────────────────────────────────────────────────

        if (string.IsNullOrWhiteSpace(order.CustomerPhone))
            errors.Add("Phone missing");

        if (!order.LineItems.Any())
            errors.Add("No line items");

        if (!string.IsNullOrWhiteSpace(order.Currency)
            && !KnownCurrencies.Contains(order.Currency))
        {
            errors.Add($"Unknown currency: {order.Currency}");
        }

        return new OrderValidationResult(isValid, errors);
    }
}
