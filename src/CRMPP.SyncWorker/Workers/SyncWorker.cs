using CRMPP.Application.Interfaces;

namespace CRMPP.SyncWorker.Workers;

/// <summary>
/// Hosted background service that drives the webshop sync on a fixed schedule.
/// Runs an immediate cycle on startup, then ticks at the configured intervals.
///
/// Orders and refunds run on independent <see cref="PeriodicTimer"/> timers so a slow
/// refund sync does not delay the next order sync cycle.
/// <see cref="PeriodicTimer"/> naturally prevents overlapping runs — the next tick is only
/// awaited after the previous iteration completes.
/// </summary>
public class SyncWorker : BackgroundService
{
    private readonly ILogger<SyncWorker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PeriodicTimer _orderTimer;
    private readonly PeriodicTimer _refundTimer;

    public SyncWorker(
        ILogger<SyncWorker> logger,
        IServiceScopeFactory scopeFactory,
        IConfiguration config)
    {
        _logger       = logger;
        _scopeFactory = scopeFactory;

        var orderMinutes  = config.GetValue("Sync:OrderSyncIntervalMinutes", 5);
        var refundMinutes = config.GetValue("Sync:RefundSyncIntervalMinutes", 10);

        _orderTimer  = new PeriodicTimer(TimeSpan.FromMinutes(orderMinutes));
        _refundTimer = new PeriodicTimer(TimeSpan.FromMinutes(refundMinutes));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SyncWorker starting — running immediate startup sync cycle");

        // Run one full cycle immediately on startup so a fresh deploy doesn't wait for the first tick
        await RunCycleAsync(SyncTypes.Orders,  stoppingToken);
        await RunCycleAsync(SyncTypes.Refunds, stoppingToken);

        // Then let both timers fire independently on their own cadences
        var orderTask  = TickLoopAsync(_orderTimer,  SyncTypes.Orders,  stoppingToken);
        var refundTask = TickLoopAsync(_refundTimer, SyncTypes.Refunds, stoppingToken);

        await Task.WhenAll(orderTask, refundTask);

        _logger.LogInformation("SyncWorker stopped");
    }

    private async Task TickLoopAsync(PeriodicTimer timer, string syncType, CancellationToken ct)
    {
        while (await timer.WaitForNextTickAsync(ct))
            await RunCycleAsync(syncType, ct);
    }

    private async Task RunCycleAsync(string syncType, CancellationToken ct)
    {
        // Each cycle gets its own DI scope — AppDbContext is Scoped and must not be shared across ticks
        using var scope       = _scopeFactory.CreateScope();
        var       syncService = scope.ServiceProvider.GetRequiredService<ISyncService>();

        try
        {
            if (syncType == SyncTypes.Orders)
                await syncService.SyncOrdersAsync(ct);
            else
                await syncService.SyncRefundsAsync(ct);

            _logger.LogInformation("{SyncType} sync cycle completed at {Time}",
                syncType, DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("{SyncType} sync cycle cancelled", syncType);
        }
        catch (Exception ex)
        {
            // Log and continue — the next tick will retry; SyncRun is already marked failed
            _logger.LogError(ex, "Unhandled error in {SyncType} sync cycle", syncType);
        }
    }

    public override void Dispose()
    {
        _orderTimer.Dispose();
        _refundTimer.Dispose();
        base.Dispose();
    }
}

/// <summary>Avoids magic strings when referring to sync types in the worker.</summary>
internal static class SyncTypes
{
    public const string Orders  = "orders";
    public const string Refunds = "refunds";
}
