namespace CRMPP.Application.Customers.Dtos;

public record CustomerDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    string LifecycleStage,
    string? CrmContactId,
    string? WebshopCustomerId,
    decimal TotalRevenue,
    int OrderCount,
    DateTime? LastOrderDate,
    bool IsDuplicateCandidate,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
