using CRMPP.Application.Interfaces;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRMPP.Services.Matching;

/// <summary>
/// Manages <see cref="CustomerIdentity"/> records — the link between a canonical customer
/// and their ID in an external system (webshop, CRM, etc.).
/// Does NOT call SaveChanges — caller controls the transaction boundary.
/// </summary>
public class CustomerIdentityService : ICustomerIdentityService
{
    private readonly AppDbContext _db;

    public CustomerIdentityService(AppDbContext db) => _db = db;

    public async Task EnsureIdentityAttachedAsync(
        Customer customer,
        string   sourceSystem,
        string   externalId,
        string?  originalEmail,
        string?  normalizedEmail,
        string?  originalPhone,
        string?  normalizedPhone,
        decimal  confidence,
        bool     isPrimary,
        CancellationToken ct = default)
    {
        var exists = await _db.CustomerIdentities.AnyAsync(
            ci => ci.CustomerId         == customer.Id
               && ci.SourceSystem       == sourceSystem
               && ci.ExternalCustomerId == externalId, ct);

        if (exists)
            return;

        _db.CustomerIdentities.Add(new CustomerIdentity
        {
            Id                  = Guid.NewGuid(),
            CustomerId          = customer.Id,
            SourceSystem        = sourceSystem,
            ExternalCustomerId  = externalId,
            OriginalEmail       = originalEmail,
            NormalizedEmail     = normalizedEmail,
            OriginalPhone       = originalPhone,
            NormalizedPhone     = normalizedPhone,
            IdentityConfidence  = confidence,
            IsPrimary           = isPrimary,
            CreatedAt           = DateTime.UtcNow,
        });
    }
}
