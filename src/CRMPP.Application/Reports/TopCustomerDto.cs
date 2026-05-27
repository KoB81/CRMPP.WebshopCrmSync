namespace CRMPP.Application.Reports;

/// <summary>Lightweight customer record for the top-N-by-revenue ranking endpoint.</summary>
public record TopCustomerDto(
    Guid    CustomerId,
    string? Name,
    string? Email,
    int     TotalOrders,
    decimal NetRevenue,
    string? CustomerSegment,
    string? LifecycleStage);
