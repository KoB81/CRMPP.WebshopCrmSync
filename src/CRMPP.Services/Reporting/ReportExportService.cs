using System.Text;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Reports;

namespace CRMPP.Services.Reporting;

/// <summary>
/// Formats report DTOs as CSV strings using <see cref="StringBuilder"/>.
/// Pure — no database access. Registered as a singleton is acceptable.
/// </summary>
public class ReportExportService : IReportExportService
{
    public string ExportDailySalesCsv(IReadOnlyList<DailySalesReportDto> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(
            "ReportDate,GrossRevenue,RefundedAmount,NetRevenue," +
            "OrderCount,AverageOrderValue,NewCustomers,RepeatCustomers,GeneratedAt");

        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(',',
                r.ReportDate.ToString("yyyy-MM-dd"),
                r.GrossRevenue,
                r.RefundedAmount,
                r.NetRevenue,
                r.OrderCount,
                r.AverageOrderValue?.ToString() ?? string.Empty,
                r.NewCustomers,
                r.RepeatCustomers,
                r.GeneratedAt.ToString("O")));
        }

        return sb.ToString();
    }

    public string ExportCustomerMetricsCsv(IReadOnlyList<CustomerMetricsSnapshotDto> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(
            "CustomerId,CustomerName,Email,TotalOrders,TotalRevenue,RefundedAmount," +
            "NetRevenue,AverageOrderValue,FirstOrderAt,LastOrderAt," +
            "CustomerLifetimeDays,CustomerSegment,CalculatedAt");

        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(',',
                r.CustomerId,
                EscapeCsvField(r.CustomerName),
                EscapeCsvField(r.Email),
                r.TotalOrders,
                r.TotalRevenue,
                r.RefundedAmount,
                r.NetRevenue,
                r.AverageOrderValue?.ToString() ?? string.Empty,
                r.FirstOrderAt?.ToString("O") ?? string.Empty,
                r.LastOrderAt?.ToString("O") ?? string.Empty,
                r.CustomerLifetimeDays?.ToString() ?? string.Empty,
                r.CustomerSegment ?? string.Empty,
                r.CalculatedAt.ToString("O")));
        }

        return sb.ToString();
    }

    /// <summary>Wraps the value in double-quotes if it contains a comma, quote, or newline.</summary>
    private static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
