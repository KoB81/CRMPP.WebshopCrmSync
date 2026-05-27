using CRMPP.Application.Interfaces;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMPP.Services.Matching;

/// <summary>
/// Creates <see cref="CustomerMergeCandidate"/> records when the matching pipeline detects
/// a probable duplicate that requires human review before merging.
/// Does NOT call SaveChanges — caller controls the transaction boundary.
/// </summary>
public class CustomerMergeCandidateService : ICustomerMergeCandidateService
{
    private readonly AppDbContext _db;
    private readonly ILogger<CustomerMergeCandidateService> _logger;

    public CustomerMergeCandidateService(AppDbContext db, ILogger<CustomerMergeCandidateService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task CreateIfNotExistsAsync(
        Customer customerA,
        Customer customerB,
        decimal  matchScore,
        bool     emailMatch,
        bool     phoneMatch,
        bool     nameMatch,
        CancellationToken ct = default)
    {
        // Check both orderings — the pair is unordered
        var exists = await _db.CustomerMergeCandidates.AnyAsync(
            m => (m.CustomerAId == customerA.Id && m.CustomerBId == customerB.Id)
              || (m.CustomerAId == customerB.Id && m.CustomerBId == customerA.Id), ct);

        if (exists)
            return;

        _db.CustomerMergeCandidates.Add(new CustomerMergeCandidate
        {
            Id          = Guid.NewGuid(),
            CustomerAId = customerA.Id,
            CustomerBId = customerB.Id,
            MatchScore  = matchScore,
            EmailMatch  = emailMatch,
            PhoneMatch  = phoneMatch,
            NameMatch   = nameMatch,
            MergeStatus = MergeStatuses.Pending,
            CreatedAt   = DateTime.UtcNow,
        });

        _logger.LogInformation(
            "Merge candidate created: {A} ↔ {B} — score {Score:F2} " +
            "(email={Email}, phone={Phone}, name={Name})",
            customerA.Id, customerB.Id, matchScore, emailMatch, phoneMatch, nameMatch);
    }
}
