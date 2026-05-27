using System.Text;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CRMPP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IDailySalesReportService      _dailySales;
    private readonly ICustomerMetricsReportService _customerMetrics;
    private readonly ISyncHealthReportService      _syncHealth;
    private readonly IReportExportService          _export;
    private readonly ReportingOptions              _opts;

    public ReportsController(
        IDailySalesReportService      dailySales,
        ICustomerMetricsReportService customerMetrics,
        ISyncHealthReportService      syncHealth,
        IReportExportService          export,
        IOptions<ReportingOptions>    opts)
    {
        _dailySales      = dailySales;
        _customerMetrics = customerMetrics;
        _syncHealth      = syncHealth;
        _export          = export;
        _opts            = opts.Value;
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Daily / monthly revenue
    // ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Daily sales aggregates for the specified date range (inclusive).</summary>
    [HttpGet("daily")]
    public async Task<IActionResult> GetDaily(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        var effectiveFrom = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var effectiveTo   = to   ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var rows = await _dailySales.GetDailyAsync(effectiveFrom, effectiveTo, ct);
        return Ok(rows);
    }

    /// <summary>Monthly revenue rollup for the specified year.</summary>
    [HttpGet("monthly")]
    public async Task<IActionResult> GetMonthly(
        [FromQuery] int? year,
        CancellationToken ct)
    {
        var effectiveYear = year ?? DateTime.UtcNow.Year;
        var rows = await _dailySales.GetMonthlyAsync(effectiveYear, ct);
        return Ok(rows);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Customer metrics
    // ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>All customer lifetime value snapshots, ordered by net revenue descending.</summary>
    [HttpGet("customers/metrics")]
    public async Task<IActionResult> GetCustomerMetrics(CancellationToken ct)
    {
        var rows = await _customerMetrics.GetAllAsync(ct);
        return Ok(rows);
    }

    /// <summary>Top N customers by net revenue. Defaults to the configured TopCustomerCount.</summary>
    [HttpGet("customers/top")]
    public async Task<IActionResult> GetTopCustomers(
        [FromQuery] int? count,
        CancellationToken ct)
    {
        var effectiveCount = count.HasValue && count.Value > 0
            ? count.Value
            : _opts.TopCustomerCount;

        var rows = await _customerMetrics.GetTopAsync(effectiveCount, ct);
        return Ok(rows);
    }

    /// <summary>Distribution of active customers across lifecycle stages with percentages.</summary>
    [HttpGet("customers/lifecycle")]
    public async Task<IActionResult> GetLifecycleDistribution(CancellationToken ct)
    {
        var result = await _customerMetrics.GetLifecycleDistributionAsync(ct);
        return Ok(result);
    }

    /// <summary>Cohort metrics: one-time vs repeat vs VIP breakdown and averages.</summary>
    [HttpGet("customers/repeat-metrics")]
    public async Task<IActionResult> GetRepeatMetrics(CancellationToken ct)
    {
        var result = await _customerMetrics.GetRepeatMetricsAsync(ct);
        return Ok(result);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Operational health
    // ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Sync run statistics and recent record-level failures.</summary>
    [HttpGet("sync-health")]
    public async Task<IActionResult> GetSyncHealth(
        [FromQuery] int recentFailures = 20,
        CancellationToken ct = default)
    {
        var result = await _syncHealth.GetAsync(recentFailures, ct);
        return Ok(result);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // CSV exports
    // ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Daily sales data as a CSV file for the specified date range.</summary>
    [HttpGet("export/daily-sales")]
    public async Task<IActionResult> ExportDailySales(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        var effectiveFrom = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var effectiveTo   = to   ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var rows     = await _dailySales.GetDailyAsync(effectiveFrom, effectiveTo, ct);
        var csv      = _export.ExportDailySalesCsv(rows);
        var filename = $"daily-sales-{effectiveFrom:yyyy-MM-dd}-to-{effectiveTo:yyyy-MM-dd}.csv";

        return File(Encoding.UTF8.GetBytes(csv), "text/csv", filename);
    }

    /// <summary>All customer metrics snapshots as a CSV file.</summary>
    [HttpGet("export/customer-metrics")]
    public async Task<IActionResult> ExportCustomerMetrics(CancellationToken ct)
    {
        var rows = await _customerMetrics.GetAllAsync(ct);
        var csv  = _export.ExportCustomerMetricsCsv(rows);

        return File(
            Encoding.UTF8.GetBytes(csv),
            "text/csv",
            $"customer-metrics-{DateTime.UtcNow:yyyy-MM-dd}.csv");
    }
}
