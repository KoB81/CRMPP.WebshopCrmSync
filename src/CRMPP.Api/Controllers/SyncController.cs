using CRMPP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<SyncController> _logger;

    public SyncController(AppDbContext db, ILogger<SyncController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpPost("orders")]
    public IActionResult TriggerOrderSync()
    {
        _logger.LogInformation("Manual order sync triggered via API");
        return Accepted(new { message = "Order sync triggered" });
    }

    [HttpPost("crm")]
    public IActionResult TriggerCrmSync()
    {
        _logger.LogInformation("Manual CRM sync triggered via API");
        return Accepted(new { message = "CRM sync triggered" });
    }

    [HttpGet("runs")]
    public async Task<IActionResult> GetSyncRuns(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var total = await _db.SyncRuns.CountAsync(ct);
        var data = await _db.SyncRuns
            .OrderByDescending(r => r.StartedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.SyncType,
                r.SyncStatus,
                r.StartedAt,
                r.FinishedAt,
                r.RecordsProcessed,
                r.RecordsFailed,
                r.ErrorSummary
            })
            .ToListAsync(ct);

        return Ok(new { total, page, pageSize, data });
    }

    [HttpGet("failures")]
    public async Task<IActionResult> GetSyncFailures(
        [FromQuery] bool resolved = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var query = _db.SyncFailures.AsQueryable();
        if (!resolved)
            query = query.Where(f => !f.Resolved);

        var total = await query.CountAsync(ct);
        var data = await query
            .OrderByDescending(f => f.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new
            {
                f.Id,
                f.SyncRunId,
                f.EntityType,
                f.ExternalReference,
                f.FailureStage,
                f.ErrorMessage,
                f.RetryCount,
                f.Resolved,
                f.CreatedAt,
                f.ResolvedAt
            })
            .ToListAsync(ct);

        return Ok(new { total, page, pageSize, data });
    }

    [HttpPost("failures/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveFailure(Guid id, CancellationToken ct = default)
    {
        var failure = await _db.SyncFailures.FindAsync(new object[] { id }, ct);
        if (failure is null) return NotFound();

        failure.Resolved = true;
        failure.ResolvedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Sync failure {Id} marked as resolved", id);
        return NoContent();
    }

    // Keep old /logs endpoint for backward compatibility — redirects to /runs
    [HttpGet("logs")]
    public async Task<IActionResult> GetSyncLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        return await GetSyncRuns(page, pageSize, ct);
    }
}
