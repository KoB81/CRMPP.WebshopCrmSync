using CRMPP.Domain.Entities;

namespace CRMPP.Application.Interfaces;

public interface ICustomerIdentityService
{
    /// <summary>
    /// Ensures a <see cref="CustomerIdentity"/> record exists for the given customer and external ID.
    /// If it already exists, this is a no-op. Does NOT call SaveChanges — caller owns the transaction.
    /// </summary>
    Task EnsureIdentityAttachedAsync(
        Customer customer,
        string   sourceSystem,
        string   externalId,
        string?  originalEmail,
        string?  normalizedEmail,
        string?  originalPhone,
        string?  normalizedPhone,
        decimal  confidence,
        bool     isPrimary,
        CancellationToken ct = default);
}
