namespace CRMPP.Application.Sync.Dtos;

public record CrmContactDto(
    string? CrmContactId,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    string LifecycleStage,
    decimal TotalRevenue,
    int OrderCount,
    DateTime? LastOrderDate
);
