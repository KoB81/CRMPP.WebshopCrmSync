using CRMPP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(AppDbContext db, ILogger<OrdersController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] Guid? customerId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var query = _db.Orders.AsQueryable();

        if (customerId.HasValue)
            query = query.Where(o => o.CustomerId == customerId);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.OrderStatus == status);

        var total = await query.CountAsync(ct);
        var data = await query
            .OrderByDescending(o => o.OrderedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id,
                o.WebshopOrderId,
                o.CustomerId,
                o.OrderStatus,
                o.GrossTotal,
                o.RefundedTotal,
                o.NetTotal,
                o.OrderedAt,
                CustomerName = o.Customer != null ? o.Customer.FullName : null
            })
            .ToListAsync(ct);

        return Ok(new { total, page, pageSize, data });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Customer)
            .Include(o => o.Refunds)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order is null) return NotFound();

        return Ok(new
        {
            order.Id,
            order.WebshopOrderId,
            order.CustomerId,
            CustomerName = order.Customer?.FullName,
            order.OrderStatus,
            order.Currency,
            order.SubtotalAmount,
            order.ShippingAmount,
            order.DiscountAmount,
            order.TaxAmount,
            order.GrossTotal,
            order.RefundedTotal,
            order.NetTotal,
            order.PaymentProvider,
            order.OrderedAt,
            Items = order.Items.Select(i => new
            {
                i.Id,
                i.ProductName,
                i.Sku,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal
            }),
            Refunds = order.Refunds.Select(r => new
            {
                r.Id,
                r.RefundedAt,
                r.RefundAmount,
                r.RefundReason
            })
        });
    }
}
