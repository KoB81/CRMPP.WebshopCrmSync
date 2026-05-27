using CRMPP.Application.Reporting;

namespace CRMPP.Application.Interfaces;

public interface ICleanupReportService
{
    /// <summary>
    /// Aggregates operational metrics for the given sync run into a <see cref="CleanupReportDto"/>.
    /// Suitable for logging, a dashboard endpoint, or a periodic digest email.
    /// </summary>
    Task<CleanupReportDto> BuildAsync(Guid syncRunId, CancellationToken ct = default);
}
