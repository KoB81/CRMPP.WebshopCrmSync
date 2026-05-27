using CRMPP.Application.Sync.Dtos;

namespace CRMPP.Application.Interfaces;

public interface IRefundProcessingService
{
    /// <summary>
    /// Stores the raw refund payload, inserts a <c>Refund</c> record, and updates the parent order's
    /// <c>RefundedTotal</c> / <c>NetTotal</c>. Idempotent — safe to call multiple times for the same refund.
    /// Does NOT call <c>SaveChanges</c> — the caller controls the transaction boundary.
    /// </summary>
    Task ProcessRefundAsync(WebshopRefundDto refund, Guid syncRunId, CancellationToken ct = default);
}
