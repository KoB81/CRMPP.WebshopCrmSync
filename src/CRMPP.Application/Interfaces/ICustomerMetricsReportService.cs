using CRMPP.Application.Reports;

namespace CRMPP.Application.Interfaces;

/// <summary>
/// Read-only queries over <c>reporting_customer_metrics</c> and the live <c>customers</c> table.
/// </summary>
public interface ICustomerMetricsReportService
{
    /// <summary>All customer metric snapshots, ordered by net revenue descending.</summary>
    Task<IReadOnlyList<CustomerMetricsSnapshotDto>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Top N customers by net revenue.</summary>
    Task<IReadOnlyList<TopCustomerDto>> GetTopAsync(int count, CancellationToken ct = default);

    /// <summary>Distribution of active customers across lifecycle stages with percentages.</summary>
    Task<LifecycleDistributionDto> GetLifecycleDistributionAsync(CancellationToken ct = default);

    /// <summary>Cohort stats: one-time vs repeat vs VIP counts and averages.</summary>
    Task<RepeatCustomerMetricsDto> GetRepeatMetricsAsync(CancellationToken ct = default);
}
