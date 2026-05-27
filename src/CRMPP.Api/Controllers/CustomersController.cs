using CRMPP.Domain;
using CRMPP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(AppDbContext db, ILogger<CustomersController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? search = null,
        [FromQuery] string? lifecycleStage = null,
        CancellationToken ct = default)
    {
        var query = _db.Customers.Where(c => c.IsActive).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c =>
                (c.FullName != null && c.FullName.Contains(search)) ||
                (c.PrimaryEmail != null && c.PrimaryEmail.Contains(search)));

        if (!string.IsNullOrWhiteSpace(lifecycleStage))
            query = query.Where(c => c.LifecycleStage == lifecycleStage);

        var total = await query.CountAsync(ct);
        var data = await query
            .OrderByDescending(c => c.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.FullName,
                c.PrimaryEmail,
                c.LifecycleStage,
                c.TotalOrders,
                c.NetRevenue,
                c.LastOrderAt,
                c.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(new { total, page, pageSize, data });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct = default)
    {
        var customer = await _db.Customers
            .Include(c => c.Identities)
            .Include(c => c.Orders.OrderByDescending(o => o.OrderedAt).Take(10))
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (customer is null) return NotFound();

        return Ok(new
        {
            customer.Id,
            customer.FullName,
            customer.PrimaryEmail,
            customer.PhoneNormalized,
            customer.City,
            customer.CountryCode,
            customer.LifecycleStage,
            customer.TotalOrders,
            customer.GrossRevenue,
            customer.RefundedAmount,
            customer.NetRevenue,
            customer.FirstOrderAt,
            customer.LastOrderAt,
            customer.CreatedAt,
            customer.UpdatedAt,
            Identities = customer.Identities.Select(i => new { i.SourceSystem, i.ExternalCustomerId, i.OriginalEmail, i.IsPrimary }),
            Orders = customer.Orders.Select(o => new
            {
                o.Id,
                o.WebshopOrderId,
                o.OrderStatus,
                o.GrossTotal,
                o.NetTotal,
                o.RefundedTotal,
                o.OrderedAt
            })
        });
    }

    [HttpGet("duplicates")]
    public async Task<IActionResult> GetDuplicateCandidates(CancellationToken ct = default)
    {
        var candidates = await _db.CustomerMergeCandidates
            .Where(m => m.MergeStatus == MergeStatuses.Pending)
            .OrderByDescending(m => m.MatchScore)
            .Take(100)
            .Select(m => new
            {
                m.Id,
                m.MatchScore,
                m.EmailMatch,
                m.PhoneMatch,
                m.NameMatch,
                m.MergeStatus,
                m.CreatedAt,
                CustomerA = new
                {
                    m.CustomerA.Id,
                    m.CustomerA.FullName,
                    m.CustomerA.PrimaryEmail,
                    m.CustomerA.LifecycleStage,
                    m.CustomerA.TotalOrders,
                    m.CustomerA.NetRevenue
                },
                CustomerB = new
                {
                    m.CustomerB.Id,
                    m.CustomerB.FullName,
                    m.CustomerB.PrimaryEmail,
                    m.CustomerB.LifecycleStage,
                    m.CustomerB.TotalOrders,
                    m.CustomerB.NetRevenue
                }
            })
            .ToListAsync(ct);

        return Ok(candidates);
    }

    [HttpPost("duplicates/{id:guid}/dismiss")]
    public async Task<IActionResult> DismissDuplicate(Guid id, CancellationToken ct = default)
    {
        var candidate = await _db.CustomerMergeCandidates.FindAsync(new object[] { id }, ct);
        if (candidate is null) return NotFound();

        candidate.MergeStatus = MergeStatuses.Rejected;
        candidate.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Merge candidate {Id} dismissed", id);
        return NoContent();
    }
}
