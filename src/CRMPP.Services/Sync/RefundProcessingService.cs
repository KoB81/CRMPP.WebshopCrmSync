using System.Text.Json;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Sync.Dtos;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMPP.Services.Sync;

/// <summary>
/// Processes a single webshop refund: stores the raw payload, inserts the <see cref="Refund"/>
/// record, and updates the parent order's <c>RefundedTotal</c> / <c>NetTotal</c>.
/// Idempotent — safe to call multiple times for the same <c>WebshopRefundId</c>.
/// Does NOT call SaveChanges — caller batches the transaction.
/// </summary>
public class RefundProcessingService : IRefundProcessingService
{
    private readonly AppDbContext                    _db;
    private readonly ICrmSyncJobService              _crmJobs;
    private readonly ILogger<RefundProcessingService> _logger;

    public RefundProcessingService(
        AppDbContext                     db,
        ICrmSyncJobService               crmJobs,
        ILogger<RefundProcessingService> logger)
    {
        _db      = db;
        _crmJobs = crmJobs;
        _logger  = logger;
    }

    public async Task ProcessRefundAsync(
        WebshopRefundDto  dto,
        Guid              syncRunId,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        // ── 1. Store raw payload (idempotent) ─────────────────────────────────────────────
        var rawAlreadyStored = await _db.RawWebshopRefunds
            .AnyAsync(r => r.WebshopRefundId == dto.RefundId, ct);

        if (!rawAlreadyStored)
        {
            _db.RawWebshopRefunds.Add(new RawWebshopRefund
            {
                Id              = Guid.NewGuid(),
                WebshopRefundId = dto.RefundId,
                WebshopOrderId  = dto.OrderId,
                Payload         = JsonSerializer.Serialize(dto),
                ReceivedAt      = now,
                SyncRunId       = syncRunId,
                CreatedAt       = now,
            });
        }

        // ── 2. Idempotency guard ──────────────────────────────────────────────────────────
        var alreadyProcessed = await _db.Refunds
            .AnyAsync(r => r.WebshopRefundId == dto.RefundId, ct);

        if (alreadyProcessed)
        {
            _logger.LogDebug("Refund {RefundId} already processed — skipping", dto.RefundId);
            return;
        }

        // ── 3. Find the parent order ──────────────────────────────────────────────────────
        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.WebshopOrderId == dto.OrderId, ct);

        if (order is null)
        {
            _logger.LogWarning(
                "Refund {RefundId} references unknown order {OrderId} — skipping",
                dto.RefundId, dto.OrderId);
            return;
        }

        // ── 4. Insert refund record ───────────────────────────────────────────────────────
        _db.Refunds.Add(new Refund
        {
            Id              = Guid.NewGuid(),
            WebshopRefundId = dto.RefundId,
            OrderId         = order.Id,
            RefundReason    = dto.Reason,
            RefundAmount    = dto.Amount,
            RefundedAt      = dto.RefundDate,
            CreatedAt       = now,
        });

        // ── 5. Update order totals (cap at GrossTotal to prevent impossible states) ───────
        order.RefundedTotal = Math.Min(order.RefundedTotal + dto.Amount, order.GrossTotal);
        order.NetTotal      = order.GrossTotal - order.RefundedTotal;

        _logger.LogDebug(
            "Processed refund {RefundId} for order {OrderId} — amount {Amount:F2}",
            dto.RefundId, dto.OrderId, dto.Amount);

        // ── 6. Enqueue CRM job for the affected customer ──────────────────────────────────
        if (order.CustomerId.HasValue)
            await _crmJobs.EnqueueAsync(order.CustomerId.Value, "upsert_contact", ct);
    }
}
