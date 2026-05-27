using CRMPP.Application.Reports;

namespace CRMPP.Application.Interfaces;

/// <summary>
/// Formats report DTOs as CSV strings. Pure — no database access.
/// </summary>
public interface IReportExportService
{
    /// <summary>Returns a UTF-8 CSV string with a header row followed by one row per daily sales record.</summary>
    string ExportDailySalesCsv(IReadOnlyList<DailySalesReportDto> rows);

    /// <summary>Returns a UTF-8 CSV string with a header row followed by one row per customer metrics snapshot.</summary>
    string ExportCustomerMetricsCsv(IReadOnlyList<CustomerMetricsSnapshotDto> rows);
}
