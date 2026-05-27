using CRMPP.Application.Matching;
using CRMPP.Application.Sync.Dtos;

namespace CRMPP.Application.Interfaces;

public interface ICustomerMatchingService
{
    /// <summary>
    /// Resolves an inbound webshop order to a canonical <c>Customer</c> record using a
    /// scoring-based priority chain (external ID → email → phone+name → phone → name+postal).
    /// <list type="bullet">
    ///   <item>Score ≥ AutoAttachThreshold → automatically attach to existing customer.</item>
    ///   <item>Score ≥ MergeCandidateMinimum → create a merge candidate + new customer.</item>
    ///   <item>Score below minimum or no match → create a new customer.</item>
    /// </list>
    /// Does NOT call <c>SaveChanges</c> — the caller controls the transaction boundary.
    /// </summary>
    Task<CustomerMatchResult> FindOrCreateAsync(WebshopOrderDto order, CancellationToken ct = default);
}
