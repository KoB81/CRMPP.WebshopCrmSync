using CRMPP.Domain.Entities;

namespace CRMPP.Application.Interfaces;

public interface ICustomerMergeCandidateService
{
    /// <summary>
    /// Creates a <see cref="CustomerMergeCandidate"/> if one does not already exist
    /// for this pair (in either direction). Does NOT call SaveChanges — caller owns the transaction.
    /// </summary>
    Task CreateIfNotExistsAsync(
        Customer customerA,
        Customer customerB,
        decimal  matchScore,
        bool     emailMatch,
        bool     phoneMatch,
        bool     nameMatch,
        CancellationToken ct = default);
}
