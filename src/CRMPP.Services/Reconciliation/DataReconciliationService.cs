using CRMPP.Application.Interfaces;
using CRMPP.Application.Reconciliation;
using CRMPP.Domain;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMPP.Services.Reconciliation;

/// <summary>
/// Read-only reconciliation pass that surfaces anomalies between raw payloads and canonical data.
/// Never modifies any data — only inspects and reports.
/// </summary>
public class DataReconciliationService : IDataReconciliationService
{
    private readonly AppDbContext                        _db;
    private readonly ILogger<DataReconciliationService> _logger;

    public DataReconciliationService(AppDbContext db, ILogger<DataReconciliationService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task<ReconciliationSummary> ReconcileAsync(Guid syncRunId, CancellationToken ct = default)
    {
        var anomalies = new List<string>();

        // ── 1. Raw orders with no canonical order ─────────────────────────────────────────
        var rawIds = await _db.RawWebshopOrders
            .Select(r => r.WebshopOrderId)
            .ToListAsync(ct);

        var canonicalIdSet = (await _db.Orders
            .Select(o => o.WebshopOrderId)
            .ToListAsync(ct)).ToHashSet();

        var unmatchedRaw = rawIds.Where(id => !canonicalIdSet.Contains(id)).ToList();
        if (unmatchedRaw.Count > 0)
        {
            var msg = $"{unmatchedRaw.Count} raw orders have no canonical order";
            anomalies.Add(msg);
            _logger.LogWarning("Reconciliation: {Message}", msg);
        }

        // ── 2. Canonical orders with no raw payload ───────────────────────────────────────
        var rawIdSet        = rawIds.ToHashSet();
        var canonicalNoRaw  = await _db.Orders
            .CountAsync(o => !rawIdSet.Contains(o.WebshopOrderId), ct);

        if (canonicalNoRaw > 0)
        {
            var msg = $"{canonicalNoRaw} canonical orders have no raw payload";
            anomalies.Add(msg);
            _logger.LogWarning("Reconciliation: {Message}", msg);
        }

        // ── 3. Orphaned refunds (refund row exists but parent order is missing) ────────────
        var orphanedRefunds = await _db.Refunds
            .Where(r => !_db.Orders.Any(o => o.Id == r.OrderId))
            .CountAsync(ct);

        if (orphanedRefunds > 0)
        {
            var msg = $"{orphanedRefunds} refunds reference missing orders";
            anomalies.Add(msg);
            _logger.LogWarning("Reconciliation: {Message}", msg);
        }

        // ── 4. Customers with orders but stale (zero) metrics ────────────────────────────
        var staleMetrics = await _db.Customers
            .Where(c => c.TotalOrders == 0 && _db.Orders.Any(o => o.CustomerId == c.Id))
            .CountAsync(ct);

        if (staleMetrics > 0)
        {
            var msg = $"{staleMetrics} customers have orders but TotalOrders = 0";
            anomalies.Add(msg);
            _logger.LogWarning("Reconciliation: {Message}", msg);
        }

        // ── 5. Customers touched in this sync run with no pending CRM job ────────────────
        var touchedCustomerIds = await _db.Orders
            .Where(o => o.SyncRunId == syncRunId && o.CustomerId != null)
            .Select(o => o.CustomerId!.Value)
            .Distinct()
            .ToListAsync(ct);

        var pendingCrmCustomerIds = await _db.CrmSyncJobs
            .Where(j => j.SyncStatus == CrmSyncStatuses.Pending
                     && touchedCustomerIds.Contains(j.CustomerId))
            .Select(j => j.CustomerId)
            .Distinct()
            .ToListAsync(ct);

        var pendingSet   = pendingCrmCustomerIds.ToHashSet();
        var missingCrmJobs = touchedCustomerIds.Count(id => !pendingSet.Contains(id));

        if (missingCrmJobs > 0)
        {
            var msg = $"{missingCrmJobs} customers touched in sync run {syncRunId} have no pending CRM job";
            anomalies.Add(msg);
            _logger.LogWarning("Reconciliation: {Message}", msg);
        }

        return new ReconciliationSummary(
            RawOrdersWithNoCanonical:  unmatchedRaw.Count,
            CanonicalOrdersWithNoRaw:  canonicalNoRaw,
            OrphanedRefunds:           orphanedRefunds,
            CustomersWithStaleMetrics: staleMetrics,
            MissingCrmJobs:            missingCrmJobs,
            Anomalies:                 anomalies);
    }
}
