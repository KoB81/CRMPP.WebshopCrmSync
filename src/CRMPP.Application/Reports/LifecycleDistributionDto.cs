namespace CRMPP.Application.Reports;

/// <summary>Distribution of active customers across lifecycle stages.</summary>
public record LifecycleDistributionDto(
    IReadOnlyList<LifecycleStageCountDto> Stages,
    int      TotalCustomers,
    DateTime GeneratedAt);

/// <summary>Count and percentage for a single lifecycle stage.</summary>
public record LifecycleStageCountDto(
    string  Stage,
    int     Count,
    decimal Percentage);
