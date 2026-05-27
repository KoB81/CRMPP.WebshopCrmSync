using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using CRMPP.Infrastructure.Persistence;
using CRMPP.Services.Reporting;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

// ── CORS — origins from config (override via Cors__AllowedOrigins__0 env var) ─────────
var corsOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:3000"];

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "CRMPP Operational API", Version = "v1" });
});

// ── Database ──────────────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Reporting options ─────────────────────────────────────────────────────────────────
builder.Services.Configure<ReportingOptions>(
    builder.Configuration.GetSection(ReportingOptions.Section));

// ── Reporting services ────────────────────────────────────────────────────────────────
builder.Services.AddScoped<IDailySalesReportService, DailySalesReportService>();
builder.Services.AddScoped<ICustomerMetricsReportService, CustomerMetricsReportService>();
builder.Services.AddScoped<ISyncHealthReportService, SyncHealthReportService>();
builder.Services.AddScoped<IReportExportService, ReportExportService>();

var app = builder.Build();

// ── Startup migrations ────────────────────────────────────────────────────────────────
// Set ApplyMigrationsOnStartup=true (or env var) to run pending EF Core migrations.
// Requires migrations to exist: see deployment/README.md#database-migrations
if (app.Configuration.GetValue<bool>("ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    app.Logger.LogInformation("Applying pending EF Core migrations...");
    await db.Database.MigrateAsync();
    app.Logger.LogInformation("Migrations applied successfully.");
}

// ── Swagger — Development and explicitly enabled environments ─────────────────────────
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("EnableSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "CRMPP API v1"));
}

// ── Health check endpoint ─────────────────────────────────────────────────────────────
app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
{
    try
    {
        await db.Database.CanConnectAsync(ct);
        return Results.Ok(new
        {
            status = "healthy",
            database = "connected",
            timestamp = DateTime.UtcNow
        });
    }
    catch (Exception ex)
    {
        return Results.Json(
            new { status = "unhealthy", database = "error", error = ex.Message, timestamp = DateTime.UtcNow },
            statusCode: 503);
    }
});

app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();
