namespace CRMPP.SyncWorker.Workers;

public class OrderSyncWorker : BackgroundService
{
    private readonly ILogger<OrderSyncWorker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeSpan _interval;

    public OrderSyncWorker(ILogger<OrderSyncWorker> logger, IServiceScopeFactory scopeFactory, IConfiguration config)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        var minutes = config.GetValue("Sync:OrderSyncIntervalMinutes", 5);
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OrderSyncWorker started. Interval: {Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSyncCycleAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Unhandled error during order sync cycle");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("OrderSyncWorker stopped");
    }

    private async Task RunSyncCycleAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        // TODO Phase 2: Resolve ISyncService and run the full sync pipeline
        // var syncService = scope.ServiceProvider.GetRequiredService<ISyncService>();
        // await syncService.SyncOrdersAsync(cancellationToken);
        // await syncService.SyncRefundsAsync(cancellationToken);
        // await syncService.SyncCustomersToCrmAsync(cancellationToken);

        _logger.LogInformation("Sync cycle completed at {Time}", DateTimeOffset.UtcNow);
    }
}
