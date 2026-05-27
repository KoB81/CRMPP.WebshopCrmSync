using CRMPP.Application.Interfaces;
using CRMPP.Application.Reporting;
using CRMPP.Domain;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Services.Reporting;

/// <summary>
/// Assembles a <see cref="CleanupReportDto"/> from persisted sync metadata for a given sync run.
/// Read-only — does not modify any data.
/// </summary>
public class CleanupReportService : ICleanupReportService
{
    private readonly AppDbContext _db;

    public CleanupReportService(AppDbContext db) => _db = db;

    public async Task<CleanupReportDto> BuildAsync(Guid syncRunId, CancellationToken ct = default)
    {
        // ── Sync run totals ───────────────────────────────────────────────────────────────
        var syncRun = await _db.SyncRuns
            .FirstOrDefaultAsync(r => r.Id == syncRunId, ct);

        var ordersProcessed = syncRun?.RecordsProcessed ?? 0;

        // ── Validation failures for this run ─────────────────────────────────────────────
        var validationFailures = await _db.SyncFailures
            .CountAsync(f => f.SyncRunId == syncRunId && f.FailureStage == "validation", ct);

        // ── Orders skipped (any failure stage) ───────────────────────────────────────────
        var ordersSkipped = await _db.SyncFailures
            .CountAsync(f => f.SyncRunId == syncRunId, ct);

        // ── New customers created during this run ─────────────────────────────────────────
        // Approximated from CustomerIdentities created with this sync run's orders
        var touchedCustomerIds = await _db.Orders
            .Where(o => o.SyncRunId == syncRunId && o.CustomerId != null)
            .Select(o => o.CustomerId!.Value)
            .Distinct()
            .ToListAsync(ct);

        // Customers whose first ever order is in this sync run → they were created in this run
        var customersCreated = await _db.Customers
            .Where(c => touchedCustomerIds.Contains(c.Id)
                     && !_db.Orders.Any(o =>
                            o.CustomerId == c.Id
                         && o.SyncRunId  != syncRunId))
            .CountAsync(ct);

        var customersAutoMatched = touchedCustomerIds.Count - customersCreated;

        // ── Merge candidates created in this run ──────────────────────────────────────────
        // Any pending merge candidate where one of the pair was touched in this run
        var mergeCandidates = await _db.CustomerMergeCandidates
            .CountAsync(m =>
                m.MergeStatus == MergeStatuses.Pending
             && (touchedCustomerIds.Contains(m.CustomerAId)
              || touchedCustomerIds.Contains(m.CustomerBId)), ct);

        // ── Reconciliation anomalies ──────────────────────────────────────────────────────
        var anomalies = new List<string>();

        // Canonical orders with no raw payload (should be zero in a healthy run)
        var rawIds       = (await _db.RawWebshopOrders.Select(r => r.WebshopOrderId).ToListAsync(ct)).ToHashSet();
        var runOrderIds  = await _db.Orders
            .Where(o => o.SyncRunId == syncRunId)
            .Select(o => o.WebshopOrderId)
            .ToListAsync(ct);

        var missingRaw = runOrderIds.Count(id => !rawIds.Contains(id));
        var reconciliationMismatches = missingRaw;

        if (missingRaw > 0)
            anomalies.Add($"{missingRaw} orders in this run have no raw payload");

        return new CleanupReportDto(
            SyncRunId:                syncRunId,
            GeneratedAt:              DateTime.UtcNow,
            OrdersProcessed:          ordersProcessed,
            OrdersSkippedValidation:  ordersSkipped,
            CustomersCreated:         customersCreated,
            CustomersAutoMatched:     customersAutoMatched,
            MergeCandidatesCreated:   mergeCandidates,
            ValidationFailures:       validationFailures,
            ReconciliationMismatches: reconciliationMismatches,
            Anomalies:                anomalies);
    }
}
