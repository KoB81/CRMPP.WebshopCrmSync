using System.Text.Json;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using CRMPP.Application.Sync.Dtos;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CRMPP.SyncWorker.Services;

/// <summary>
/// Orchestrates the full webshop → PostgreSQL synchronization pipeline.
/// Implements <see cref="ISyncService"/> — consumed by <c>SyncWorker</c> through DI.
/// </summary>
public class WebshopSyncService : ISyncService
{
    private const int PageSize = 50;

    private readonly AppDbContext                    _db;
    private readonly IWebshopApiClient               _webshop;
    private readonly ICustomerMatchingService        _customerMatching;
    private readonly ICrmSyncJobService              _crmJobs;
    private readonly IRefundProcessingService        _refundProcessor;
    private readonly ICustomerMetricsService         _customerMetrics;
    private readonly IOrderValidationService         _orderValidator;
    private readonly IDataReconciliationService      _reconciliation;
    private readonly IReportingAggregationService    _reportingAggregation;
    private readonly ReconciliationOptions           _reconciliationOpts;
    private readonly ILogger<WebshopSyncService>     _logger;

    public WebshopSyncService(
        AppDbContext                     db,
        IWebshopApiClient                webshop,
        ICustomerMatchingService         customerMatching,
        ICrmSyncJobService               crmJobs,
        IRefundProcessingService         refundProcessor,
        ICustomerMetricsService          customerMetrics,
        IOrderValidationService          orderValidator,
        IDataReconciliationService       reconciliation,
        IReportingAggregationService     reportingAggregation,
        IOptions<ReconciliationOptions>  reconciliationOpts,
        ILogger<WebshopSyncService>      logger)
    {
        _db                   = db;
        _webshop              = webshop;
        _customerMatching     = customerMatching;
        _crmJobs              = crmJobs;
        _refundProcessor      = refundProcessor;
        _customerMetrics      = customerMetrics;
        _orderValidator       = orderValidator;
        _reconciliation       = reconciliation;
        _reportingAggregation = reportingAggregation;
        _reconciliationOpts   = reconciliationOpts.Value;
        _logger               = logger;
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Order sync
    // ─────────────────────────────────────────────────────────────────────────────────────

    public async Task SyncOrdersAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting order sync");

        var lastCursor = await GetLastCursorAsync("orders", cancellationToken);
        _logger.LogInformation(
            "Order sync cursor: {Cursor}", lastCursor?.ToString("O") ?? "(full sync)");

        var syncRun = new SyncRun
        {
            Id         = Guid.NewGuid(),
            SyncType   = "orders",
            SyncStatus = SyncStatuses.InProgress,
            StartedAt  = DateTime.UtcNow,
            CreatedAt  = DateTime.UtcNow,
        };
        _db.SyncRuns.Add(syncRun);
        await _db.SaveChangesAsync(cancellationToken);

        int processedCount = 0;
        int failedCount    = 0;
        var maxCursor      = lastCursor;
        int page           = 1;

        try
        {
            while (true)
            {
                _logger.LogDebug("Fetching orders page {Page}", page);
                var result = await _webshop.GetOrdersAsync(page, PageSize, lastCursor, cancellationToken);

                foreach (var order in result.Items)
                {
                    try
                    {
                        await ProcessOrderAsync(order, syncRun.Id, cancellationToken);
                        if (maxCursor is null || order.UpdatedAt > maxCursor)
                            maxCursor = order.UpdatedAt;
                        processedCount++;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Failed to process order {OrderId}", order.OrderId);
                        _db.SyncFailures.Add(new SyncFailure
                        {
                            Id                = Guid.NewGuid(),
                            SyncRunId         = syncRun.Id,
                            EntityType        = "order",
                            ExternalReference = order.OrderId,
                            FailureStage      = "sync",
                            ErrorMessage      = ex.Message,
                            Resolved          = false,
                            CreatedAt         = DateTime.UtcNow,
                        });
                        failedCount++;
                    }
                }

                await _db.SaveChangesAsync(cancellationToken);
                _logger.LogDebug(
                    "Page {Page} committed — {Count} orders processed", page, result.Items.Count());

                if (!result.HasNextPage)
                    break;

                page++;
            }

            // Post-sync reconciliation (when enabled)
            if (_reconciliationOpts.Enabled && _reconciliationOpts.RunAfterSync)
            {
                _logger.LogInformation("Running post-sync reconciliation for run {SyncRunId}", syncRun.Id);
                var summary = await _reconciliation.ReconcileAsync(syncRun.Id, cancellationToken);
                if (summary.Anomalies.Count > 0)
                {
                    _logger.LogWarning(
                        "Reconciliation found {Count} anomalies after sync run {Id}",
                        summary.Anomalies.Count, syncRun.Id);
                }
            }

            // Post-sync reporting aggregation — stages EF changes, persisted by the finally SaveChanges
            await _reportingAggregation.RunAsync(syncRun.Id, cancellationToken);

            syncRun.SyncStatus           = failedCount == 0 ? SyncStatuses.Completed : SyncStatuses.PartialSuccess;
            syncRun.LastSuccessfulCursor = maxCursor;
            syncRun.FinishedAt           = DateTime.UtcNow;
            syncRun.RecordsProcessed     = processedCount;
            syncRun.RecordsFailed        = failedCount;

            _logger.LogInformation(
                "Order sync finished — {Processed} processed, {Failed} failed, status: {Status}, cursor: {Cursor}",
                processedCount, failedCount, syncRun.SyncStatus, maxCursor?.ToString("O"));
        }
        catch (OperationCanceledException)
        {
            syncRun.SyncStatus   = SyncStatuses.Failed;
            syncRun.FinishedAt   = DateTime.UtcNow;
            syncRun.ErrorSummary = "Sync cancelled";
            _logger.LogWarning("Order sync cancelled");
            throw;
        }
        catch (Exception ex)
        {
            syncRun.SyncStatus       = SyncStatuses.Failed;
            syncRun.FinishedAt       = DateTime.UtcNow;
            syncRun.RecordsProcessed = processedCount;
            syncRun.RecordsFailed    = failedCount;
            syncRun.ErrorSummary     = ex.Message;
            _logger.LogError(ex, "Order sync failed with unhandled exception");
        }
        finally
        {
            await _db.SaveChangesAsync(CancellationToken.None);
        }
    }

    private async Task ProcessOrderAsync(WebshopOrderDto dto, Guid syncRunId, CancellationToken ct)
    {
        // ── 0. Validate — critical failures create a SyncFailure and skip the record ──────
        var validation = _orderValidator.Validate(dto);
        if (!validation.IsValid)
        {
            _db.SyncFailures.Add(new SyncFailure
            {
                Id                = Guid.NewGuid(),
                SyncRunId         = syncRunId,
                EntityType        = "order",
                ExternalReference = dto.OrderId,
                FailureStage      = "validation",
                ErrorMessage      = string.Join("; ", validation.Errors),
                Resolved          = false,
                CreatedAt         = DateTime.UtcNow,
            });
            _logger.LogWarning(
                "Order {Id} failed validation: {Errors}",
                dto.OrderId, string.Join("; ", validation.Errors));
            return;
        }

        // Non-critical warnings (phone missing, no line items, unknown currency, etc.)
        if (validation.Errors.Count > 0)
        {
            _logger.LogDebug(
                "Order {Id} validation warnings: {Warnings}",
                dto.OrderId, string.Join("; ", validation.Errors));
        }

        // ── i. Store raw payload ──────────────────────────────────────────────────────────
        await StoreRawOrderAsync(dto, syncRunId, ct);

        // ── ii. Resolve customer (scoring-based matching) ─────────────────────────────────
        var matchResult = await _customerMatching.FindOrCreateAsync(dto, ct);
        var customer    = matchResult.Customer;

        if (matchResult.IsNewCustomer)
            _logger.LogDebug("New customer created for order {OrderId}", dto.OrderId);
        else
            _logger.LogDebug(
                "Order {OrderId} matched to customer {CustomerId} via {Signal} (score {Score:F2})",
                dto.OrderId, customer.Id, matchResult.MatchedOn, matchResult.Score);

        // ── iii. Upsert order ─────────────────────────────────────────────────────────────
        await UpsertOrderAsync(dto, customer.Id, syncRunId, ct);

        // ── iv. Recalculate customer metrics ──────────────────────────────────────────────
        await _customerMetrics.RecalculateAsync(customer, ct);

        // ── v. Queue CRM job ──────────────────────────────────────────────────────────────
        await _crmJobs.EnqueueAsync(customer.Id, "upsert_contact", ct);
    }

    private async Task StoreRawOrderAsync(WebshopOrderDto dto, Guid syncRunId, CancellationToken ct)
    {
        var alreadyStored = await _db.RawWebshopOrders
            .AnyAsync(r => r.WebshopOrderId == dto.OrderId, ct);

        if (alreadyStored)
            return;

        _db.RawWebshopOrders.Add(new RawWebshopOrder
        {
            Id             = Guid.NewGuid(),
            WebshopOrderId = dto.OrderId,
            Payload        = JsonSerializer.Serialize(dto),
            SourceSystem   = "webshop",
            ReceivedAt     = DateTime.UtcNow,
            SyncRunId      = syncRunId,
            CreatedAt      = DateTime.UtcNow,
        });
    }

    private async Task UpsertOrderAsync(WebshopOrderDto dto, Guid customerId, Guid syncRunId, CancellationToken ct)
    {
        var existing = await _db.Orders
            .FirstOrDefaultAsync(o => o.WebshopOrderId == dto.OrderId, ct);

        if (existing is null)
        {
            var orderId = Guid.NewGuid();
            _db.Orders.Add(new Order
            {
                Id               = orderId,
                WebshopOrderId   = dto.OrderId,
                CustomerId       = customerId,
                OrderStatus      = dto.Status,
                Currency         = dto.Currency,
                SubtotalAmount   = dto.SubtotalAmount,
                ShippingAmount   = dto.ShippingAmount,
                DiscountAmount   = dto.DiscountAmount,
                TaxAmount        = dto.TaxAmount,
                GrossTotal       = dto.GrossTotal,
                RefundedTotal    = dto.RefundedTotal,
                NetTotal         = dto.NetTotal,
                PaymentProvider  = dto.PaymentProvider,
                PaymentReference = dto.PaymentReference,
                SourceSystem     = "webshop",
                OrderedAt        = dto.OrderedAt,
                UpdatedAt        = dto.UpdatedAt,
                ImportedAt       = DateTime.UtcNow,
                SyncRunId        = syncRunId,
            });

            foreach (var li in dto.LineItems)
            {
                _db.OrderItems.Add(new OrderItem
                {
                    Id          = Guid.NewGuid(),
                    OrderId     = orderId,
                    Sku         = li.Sku,
                    ProductName = li.ProductName,
                    Quantity    = li.Quantity,
                    UnitPrice   = li.UnitPrice,
                    TaxRate     = li.TaxRate,
                    LineTotal   = li.LineTotal,
                    CreatedAt   = DateTime.UtcNow,
                });
            }
        }
        else
        {
            // Partial update — only mutable fields change after an order is placed
            existing.OrderStatus   = dto.Status;
            existing.RefundedTotal = dto.RefundedTotal;
            existing.NetTotal      = dto.NetTotal;
            existing.UpdatedAt     = dto.UpdatedAt;
            existing.SyncRunId     = syncRunId;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Refund sync
    // ─────────────────────────────────────────────────────────────────────────────────────

    public async Task SyncRefundsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting refund sync");

        var lastCursor = await GetLastCursorAsync("refunds", cancellationToken);
        _logger.LogInformation(
            "Refund sync cursor: {Cursor}", lastCursor?.ToString("O") ?? "(full sync)");

        var syncRun = new SyncRun
        {
            Id         = Guid.NewGuid(),
            SyncType   = "refunds",
            SyncStatus = SyncStatuses.InProgress,
            StartedAt  = DateTime.UtcNow,
            CreatedAt  = DateTime.UtcNow,
        };
        _db.SyncRuns.Add(syncRun);
        await _db.SaveChangesAsync(cancellationToken);

        int processedCount = 0;
        int failedCount    = 0;
        var maxCursor      = lastCursor;
        int page           = 1;

        try
        {
            while (true)
            {
                _logger.LogDebug("Fetching refunds page {Page}", page);
                var result = await _webshop.GetRefundsAsync(page, PageSize, lastCursor, cancellationToken);

                foreach (var refund in result.Items)
                {
                    try
                    {
                        await _refundProcessor.ProcessRefundAsync(refund, syncRun.Id, cancellationToken);
                        if (maxCursor is null || refund.RefundDate > maxCursor)
                            maxCursor = refund.RefundDate;
                        processedCount++;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Failed to process refund {RefundId}", refund.RefundId);
                        _db.SyncFailures.Add(new SyncFailure
                        {
                            Id                = Guid.NewGuid(),
                            SyncRunId         = syncRun.Id,
                            EntityType        = "refund",
                            ExternalReference = refund.RefundId,
                            FailureStage      = "sync",
                            ErrorMessage      = ex.Message,
                            Resolved          = false,
                            CreatedAt         = DateTime.UtcNow,
                        });
                        failedCount++;
                    }
                }

                await _db.SaveChangesAsync(cancellationToken);
                _logger.LogDebug(
                    "Refund page {Page} committed — {Count} refunds processed", page, result.Items.Count());

                if (!result.HasNextPage)
                    break;

                page++;
            }

            syncRun.SyncStatus           = failedCount == 0 ? SyncStatuses.Completed : SyncStatuses.PartialSuccess;
            syncRun.LastSuccessfulCursor = maxCursor;
            syncRun.FinishedAt           = DateTime.UtcNow;
            syncRun.RecordsProcessed     = processedCount;
            syncRun.RecordsFailed        = failedCount;

            _logger.LogInformation(
                "Refund sync finished — {Processed} processed, {Failed} failed, status: {Status}",
                processedCount, failedCount, syncRun.SyncStatus);
        }
        catch (OperationCanceledException)
        {
            syncRun.SyncStatus   = SyncStatuses.Failed;
            syncRun.FinishedAt   = DateTime.UtcNow;
            syncRun.ErrorSummary = "Sync cancelled";
            _logger.LogWarning("Refund sync cancelled");
            throw;
        }
        catch (Exception ex)
        {
            syncRun.SyncStatus       = SyncStatuses.Failed;
            syncRun.FinishedAt       = DateTime.UtcNow;
            syncRun.RecordsProcessed = processedCount;
            syncRun.RecordsFailed    = failedCount;
            syncRun.ErrorSummary     = ex.Message;
            _logger.LogError(ex, "Refund sync failed with unhandled exception");
        }
        finally
        {
            await _db.SaveChangesAsync(CancellationToken.None);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // CRM push (future phase)
    // ─────────────────────────────────────────────────────────────────────────────────────

    public Task SyncCustomersToCrmAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogWarning(
            "SyncCustomersToCrmAsync called but CRM push is not yet implemented — skipping");
        return Task.CompletedTask;
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Shared helpers
    // ─────────────────────────────────────────────────────────────────────────────────────

    private async Task<DateTime?> GetLastCursorAsync(string syncType, CancellationToken ct)
        => await _db.SyncRuns
            .Where(r => r.SyncType == syncType
                     && (r.SyncStatus == SyncStatuses.Completed || r.SyncStatus == SyncStatuses.PartialSuccess)
                     && r.LastSuccessfulCursor != null)
            .OrderByDescending(r => r.FinishedAt)
            .Select(r => r.LastSuccessfulCursor)
            .FirstOrDefaultAsync(ct);
}
