using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using CRMPP.Infrastructure.ExternalClients.Crm;
using CRMPP.Infrastructure.ExternalClients.Webshop;
using CRMPP.Infrastructure.Persistence;
using CRMPP.Services.Lifecycle;
using CRMPP.Services.Matching;
using CRMPP.Services.Metrics;
using CRMPP.Services.Normalization;
using CRMPP.Services.Reconciliation;
using CRMPP.Services.Reporting;
// (ReportingAggregationService is in CRMPP.Services.Reporting)
using CRMPP.Services.Sync;
using CRMPP.Services.Validation;
using CRMPP.SyncWorker.Services;
using CRMPP.SyncWorker.Workers;
using Microsoft.EntityFrameworkCore;
using Serilog;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((ctx, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration))
    .ConfigureServices((hostContext, services) =>
    {
        var config = hostContext.Configuration;

        // ── Database ──────────────────────────────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("DefaultConnection")));

        // ── HTTP clients — standard resilience pipeline (Polly v8)
        //    Provides: per-attempt timeout (10s), 3 retries with exponential back-off, circuit breaker
        services.AddHttpClient<IWebshopApiClient, WebshopApiClient>(c =>
            c.BaseAddress = new Uri(config["WebshopApi:BaseUrl"]!))
            .AddStandardResilienceHandler();

        services.AddHttpClient<ICrmClient, CrmApiClient>(c =>
            c.BaseAddress = new Uri(config["CrmApi:BaseUrl"]!))
            .AddStandardResilienceHandler();

        // ── Options (configurable thresholds and behaviour) ───────────────────────────────
        services.Configure<NormalizationOptions>(
            config.GetSection(NormalizationOptions.Section));
        services.Configure<CustomerMatchingOptions>(
            config.GetSection(CustomerMatchingOptions.Section));
        services.Configure<LifecycleStageOptions>(
            config.GetSection(LifecycleStageOptions.Section));
        services.Configure<ReconciliationOptions>(
            config.GetSection(ReconciliationOptions.Section));
        services.Configure<ReportingOptions>(
            config.GetSection(ReportingOptions.Section));

        // ── Pure / stateless services ─────────────────────────────────────────────────────
        services.AddScoped<ICustomerNormalizationService, CustomerNormalizationService>();
        services.AddScoped<ILifecycleStageService, LifecycleStageService>();
        services.AddScoped<IOrderValidationService, OrderValidationService>();

        // ── DB-dependent matching services ────────────────────────────────────────────────
        services.AddScoped<ICustomerIdentityService, CustomerIdentityService>();
        services.AddScoped<ICustomerMergeCandidateService, CustomerMergeCandidateService>();
        services.AddScoped<ICustomerMatchingService, CustomerMatchingService>();

        // ── Sync pipeline services ────────────────────────────────────────────────────────
        services.AddScoped<ICrmSyncJobService, CrmSyncJobService>();
        services.AddScoped<IRefundProcessingService, RefundProcessingService>();
        services.AddScoped<ICustomerMetricsService, CustomerMetricsService>();

        // ── Reconciliation and cleanup reporting ──────────────────────────────────────────
        services.AddScoped<IDataReconciliationService, DataReconciliationService>();
        services.AddScoped<ICleanupReportService, CleanupReportService>();

        // ── Reporting aggregation (post-sync) ─────────────────────────────────────────────
        services.AddScoped<IReportingAggregationService, ReportingAggregationService>();

        // ── Orchestrator ──────────────────────────────────────────────────────────────────
        services.AddScoped<ISyncService, WebshopSyncService>();

        // ── Hosted worker ─────────────────────────────────────────────────────────────────
        services.AddHostedService<SyncWorker>();
    })
    .Build();

await host.RunAsync();
