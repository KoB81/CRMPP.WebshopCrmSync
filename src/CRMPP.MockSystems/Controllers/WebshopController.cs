using CRMPP.MockSystems.Data;
using Microsoft.AspNetCore.Mvc;

namespace CRMPP.MockSystems.Controllers;

[ApiController]
[Route("api/webshop")]
public class WebshopController : ControllerBase
{
    private readonly FakeDataStore _store;

    public WebshopController(FakeDataStore store) => _store = store;

    // -------------------------------------------------------------------------
    // GET /api/webshop/orders
    // Supports incremental sync via ?updatedSince= (ISO 8601 UTC).
    // Always sorted by updatedAt ascending — the only sort order that produces
    // correct page boundaries during multi-page incremental sync.
    // -------------------------------------------------------------------------

    [HttpGet("orders")]
    public IActionResult GetOrders(
        [FromQuery] int       page         = 1,
        [FromQuery] int       pageSize     = 50,
        [FromQuery] DateTime? updatedSince = null)
    {
        AddRateLimitHeaders();

        if (page < 1)
            return BadRequest(new { error = "page must be >= 1" });
        if (pageSize < 1 || pageSize > 200)
            return BadRequest(new { error = "pageSize must be between 1 and 200" });

        var query = _store.Orders.AsEnumerable();

        if (updatedSince.HasValue)
            query = query.Where(o => o.UpdatedAt >= updatedSince.Value);

        // Stable ascending sort — ensures page N+1 picks up where page N ended
        query = query.OrderBy(o => o.UpdatedAt);

        var totalCount = query.Count();

        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapOrder);

        return Ok(new { items, totalCount, page, pageSize });
    }

    // -------------------------------------------------------------------------
    // GET /api/webshop/orders/{orderId}
    // -------------------------------------------------------------------------

    [HttpGet("orders/{orderId}")]
    public IActionResult GetOrder(string orderId)
    {
        AddRateLimitHeaders();

        var order = _store.Orders.FirstOrDefault(o => o.OrderId == orderId);
        if (order is null)
            return NotFound(new { error = $"Order '{orderId}' not found." });

        return Ok(MapOrder(order));
    }

    // -------------------------------------------------------------------------
    // GET /api/webshop/refunds
    // Paginated; optional ?since= filter on refundDate.
    // -------------------------------------------------------------------------

    [HttpGet("refunds")]
    public IActionResult GetRefunds(
        [FromQuery] DateTime? since    = null,
        [FromQuery] int       page     = 1,
        [FromQuery] int       pageSize = 50)
    {
        AddRateLimitHeaders();

        if (page < 1)
            return BadRequest(new { error = "page must be >= 1" });
        if (pageSize < 1 || pageSize > 200)
            return BadRequest(new { error = "pageSize must be between 1 and 200" });

        var query = _store.Refunds.AsEnumerable();

        if (since.HasValue)
            query = query.Where(r => r.RefundDate >= since.Value);

        // totalCount reflects the filtered set — callers need to know how many
        // pages remain in the incremental window, not the total ever
        var totalCount = query.Count();

        var items = query
            .OrderBy(r => r.RefundDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                refundId   = r.RefundId,
                orderId    = r.Order.OrderId,
                amount     = r.Amount,
                reason     = r.Reason,
                refundDate = r.RefundDate,
            });

        return Ok(new { items, totalCount, page, pageSize });
    }

    // -------------------------------------------------------------------------
    // GET /api/webshop/customers/{customerId}
    // -------------------------------------------------------------------------

    [HttpGet("customers/{customerId}")]
    public IActionResult GetCustomer(string customerId)
    {
        AddRateLimitHeaders();

        var customer = _store.Customers.FirstOrDefault(c => c.CustomerId == customerId);
        if (customer is null)
            return NotFound(new { error = $"Customer '{customerId}' not found." });

        return Ok(new
        {
            customerId  = customer.CustomerId,
            email       = customer.Email,
            firstName   = customer.FirstName,
            lastName    = customer.LastName,
            phone       = customer.Phone,
            countryCode = customer.CountryCode,
            city        = customer.City,
            postalCode  = customer.PostalCode,
        });
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Maps a FakeOrder to the full API response shape.
    /// Used by both list and single-order endpoints to guarantee consistency.
    /// </summary>
    private static object MapOrder(FakeOrder o) => new
    {
        orderId            = o.OrderId,
        customerId         = o.Customer.CustomerId,
        customerEmail      = o.Customer.Email,
        customerFirstName  = o.Customer.FirstName,
        customerLastName   = o.Customer.LastName,
        customerPhone      = o.Customer.Phone,
        customerCountry    = o.Customer.CountryCode,
        customerCity       = o.Customer.City,
        customerPostalCode = o.Customer.PostalCode,

        status   = o.Status,
        currency = o.Currency,

        subtotalAmount = o.SubtotalAmount,
        shippingAmount = o.ShippingAmount,
        discountAmount = o.DiscountAmount,
        taxAmount      = o.TaxAmount,
        grossTotal     = o.GrossTotal,
        refundedTotal  = o.RefundedTotal,
        netTotal       = o.NetTotal,

        paymentProvider  = o.PaymentProvider,
        paymentReference = o.PaymentReference,

        lineItems = o.LineItems.Select(li => new
        {
            sku         = li.Sku,
            productName = li.ProductName,
            quantity    = li.Quantity,
            unitPrice   = li.UnitPrice,
            taxRate     = li.TaxRate,
            lineTotal   = li.LineTotal,
        }),

        orderedAt = o.OrderedAt,
        updatedAt = o.UpdatedAt,
    };

    /// <summary>
    /// Adds informational rate-limit headers to every response.
    /// Values are static in Phase 3 — the sync worker reads them but no actual
    /// throttling is enforced by the mock.
    /// </summary>
    private void AddRateLimitHeaders()
    {
        var resetAt = new DateTimeOffset(
            DateTime.UtcNow.Date.AddHours(DateTime.UtcNow.Hour + 1),
            TimeSpan.Zero);

        Response.Headers["X-RateLimit-Limit"]     = "1000";
        Response.Headers["X-RateLimit-Remaining"] = "999";
        Response.Headers["X-RateLimit-Reset"]     = resetAt.ToUnixTimeSeconds().ToString();
    }
}
