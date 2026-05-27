using CRMPP.Application.Interfaces;
using CRMPP.Application.Matching;
using CRMPP.Application.Options;
using CRMPP.Application.Sync.Dtos;
using CRMPP.Domain;
using CRMPP.Domain.Entities;
using CRMPP.Infrastructure.Persistence;
using CRMPP.Services.Normalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CRMPP.Services.Matching;

/// <summary>
/// Resolves an incoming webshop order to a canonical <see cref="Customer"/> using a
/// scoring-based priority chain. Thresholds are configurable via
/// <see cref="CustomerMatchingOptions"/>.
/// <para>
/// Does NOT call SaveChanges — the caller controls the transaction boundary.
/// </para>
/// </summary>
public class CustomerMatchingService : ICustomerMatchingService
{
    private readonly AppDbContext                        _db;
    private readonly ICustomerNormalizationService       _normalizer;
    private readonly ICustomerIdentityService            _identities;
    private readonly ICustomerMergeCandidateService      _mergeCandidates;
    private readonly CustomerMatchingOptions             _opts;
    private readonly ILogger<CustomerMatchingService>    _logger;

    public CustomerMatchingService(
        AppDbContext                        db,
        ICustomerNormalizationService       normalizer,
        ICustomerIdentityService            identities,
        ICustomerMergeCandidateService      mergeCandidates,
        IOptions<CustomerMatchingOptions>   opts,
        ILogger<CustomerMatchingService>    logger)
    {
        _db              = db;
        _normalizer      = normalizer;
        _identities      = identities;
        _mergeCandidates = mergeCandidates;
        _opts            = opts.Value;
        _logger          = logger;
    }

    public async Task<CustomerMatchResult> FindOrCreateAsync(
        WebshopOrderDto   order,
        CancellationToken ct = default)
    {
        // ── Normalize incoming signals ────────────────────────────────────────────────────
        var normEmail   = _normalizer.NormalizeEmail(order.CustomerEmail);
        var normPhone   = _normalizer.NormalizePhone(order.CustomerPhone);
        var normFirst   = _normalizer.NormalizeName(order.CustomerFirstName);
        var normLast    = _normalizer.NormalizeName(order.CustomerLastName);
        var fullName    = $"{normFirst} {normLast}".Trim();
        var compName    = AccentStripper.Strip(fullName).ToLowerInvariant();
        var postalCode  = order.CustomerPostalCode?.Trim().ToUpperInvariant();

        const string sourceSystem = "webshop";
        var externalId = order.CustomerId;

        // ─────────────────────────────────────────────────────────────────────────────────
        // Priority 1 — exact external ID match via CustomerIdentities
        // ─────────────────────────────────────────────────────────────────────────────────
        var byExternalId = await _db.CustomerIdentities
            .Where(ci => ci.SourceSystem == sourceSystem && ci.ExternalCustomerId == externalId)
            .Select(ci => ci.Customer)
            .FirstOrDefaultAsync(ct);

        if (byExternalId is not null)
        {
            _logger.LogDebug(
                "Customer matched by external ID {ExternalId} → {CustomerId}",
                externalId, byExternalId.Id);

            await _identities.EnsureIdentityAttachedAsync(
                byExternalId, sourceSystem, externalId,
                order.CustomerEmail, normEmail,
                order.CustomerPhone, normPhone,
                confidence: 1.00m, isPrimary: true, ct);

            return new CustomerMatchResult(
                Customer: byExternalId,
                Score: 1.00m,
                MatchedOn: "external_id",
                IsNewCustomer: false,
                IsMergeCandidate: false);
        }

        // ─────────────────────────────────────────────────────────────────────────────────
        // Priority 2 — exact normalized email match on the Customer table
        // ─────────────────────────────────────────────────────────────────────────────────
        if (!string.IsNullOrEmpty(normEmail))
        {
            var byEmail = await _db.Customers
                .FirstOrDefaultAsync(c => c.NormalizedEmail == normEmail, ct);

            if (byEmail is not null)
            {
                _logger.LogDebug(
                    "Customer matched by email {Email} → {CustomerId}", normEmail, byEmail.Id);

                await _identities.EnsureIdentityAttachedAsync(
                    byEmail, sourceSystem, externalId,
                    order.CustomerEmail, normEmail,
                    order.CustomerPhone, normPhone,
                    confidence: 0.95m, isPrimary: false, ct);

                return new CustomerMatchResult(
                    Customer: byEmail,
                    Score: 0.95m,
                    MatchedOn: "email",
                    IsNewCustomer: false,
                    IsMergeCandidate: false);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────────
        // Priority 3 — phone candidates (top 5 by recency), scored by the pure scorer
        // ─────────────────────────────────────────────────────────────────────────────────
        if (!string.IsNullOrEmpty(normPhone))
        {
            var phoneCandidates = await _db.CustomerIdentities
                .Where(ci => ci.NormalizedPhone == normPhone)
                .Select(ci => ci.Customer)
                .Distinct()
                .OrderByDescending(c => c.LastOrderAt ?? c.CreatedAt)
                .Take(5)
                .ToListAsync(ct);

            Customer?      bestCandidate = null;
            decimal        bestScore     = 0m;
            string         bestSignal    = "none";

            foreach (var candidate in phoneCandidates)
            {
                var candidateCompName = AccentStripper
                    .Strip(_normalizer.NormalizeName(candidate.FullName ?? string.Empty))
                    .ToLowerInvariant();

                var (score, signal) = CustomerMatchingScorer.Score(
                    incomingNormalizedEmail:  normEmail,
                    candidateNormalizedEmail: candidate.NormalizedEmail,
                    incomingExternalId:       externalId,
                    candidateExternalId:      null,          // already checked above
                    incomingNormalizedPhone:  normPhone,
                    candidateNormalizedPhone: normPhone,     // candidate is from phone filter
                    incomingComparisonName:   compName,
                    candidateComparisonName:  candidateCompName,
                    incomingPostalCode:       postalCode,
                    candidatePostalCode:      candidate.PostalCode?.Trim().ToUpperInvariant());

                if (score > bestScore)
                {
                    bestScore     = score;
                    bestSignal    = signal;
                    bestCandidate = candidate;
                }
            }

            if (bestCandidate is not null && bestScore >= _opts.AutoAttachThreshold)
            {
                _logger.LogDebug(
                    "Customer matched by {Signal} (score {Score:F2}) → {CustomerId}",
                    bestSignal, bestScore, bestCandidate.Id);

                await _identities.EnsureIdentityAttachedAsync(
                    bestCandidate, sourceSystem, externalId,
                    order.CustomerEmail, normEmail,
                    order.CustomerPhone, normPhone,
                    confidence: bestScore, isPrimary: false, ct);

                return new CustomerMatchResult(
                    Customer: bestCandidate,
                    Score: bestScore,
                    MatchedOn: bestSignal,
                    IsNewCustomer: false,
                    IsMergeCandidate: false);
            }

            // Below auto-attach but above merge-candidate minimum → flag for human review
            if (bestCandidate is not null && bestScore >= _opts.MergeCandidateMinimum)
            {
                _logger.LogDebug(
                    "Merge candidate flagged: score {Score:F2} ({Signal}) — creating new customer",
                    bestScore, bestSignal);

                var newCustomer = CreateNewCustomer(
                    order, normEmail, normPhone, normFirst, normLast);
                _db.Customers.Add(newCustomer);

                await _identities.EnsureIdentityAttachedAsync(
                    newCustomer, sourceSystem, externalId,
                    order.CustomerEmail, normEmail,
                    order.CustomerPhone, normPhone,
                    confidence: bestScore, isPrimary: true, ct);

                await _mergeCandidates.CreateIfNotExistsAsync(
                    customerA:  newCustomer,
                    customerB:  bestCandidate,
                    matchScore: bestScore,
                    emailMatch: bestSignal == "email",
                    phoneMatch: bestSignal is "phone" or "phone_name",
                    nameMatch:  bestSignal is "phone_name" or "name_postal",
                    ct);

                return new CustomerMatchResult(
                    Customer: newCustomer,
                    Score: bestScore,
                    MatchedOn: bestSignal,
                    IsNewCustomer: true,
                    IsMergeCandidate: true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────────
        // No match above minimum — create a new customer
        // ─────────────────────────────────────────────────────────────────────────────────
        _logger.LogDebug(
            "No match found for external ID {ExternalId} / email {Email} — creating new customer",
            externalId, normEmail);

        var created = CreateNewCustomer(order, normEmail, normPhone, normFirst, normLast);
        _db.Customers.Add(created);

        await _identities.EnsureIdentityAttachedAsync(
            created, sourceSystem, externalId,
            order.CustomerEmail, normEmail,
            order.CustomerPhone, normPhone,
            confidence: 1.00m, isPrimary: true, ct);

        return new CustomerMatchResult(
            Customer: created,
            Score: 0.00m,
            MatchedOn: "created",
            IsNewCustomer: true,
            IsMergeCandidate: false);
    }

    // ─────────────────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────────────────

    private static Customer CreateNewCustomer(
        WebshopOrderDto order,
        string?         normEmail,
        string?         normPhone,
        string          normFirst,
        string          normLast)
    {
        var now = DateTime.UtcNow;

        return new Customer
        {
            Id              = Guid.NewGuid(),
            FirstName       = normFirst,
            LastName        = normLast,
            FullName        = $"{normFirst} {normLast}".Trim(),
            NormalizedEmail = normEmail,
            PrimaryEmail    = order.CustomerEmail?.Trim(),
            PhoneNormalized = normPhone,
            PhoneOriginal   = order.CustomerPhone?.Trim(),
            CountryCode     = order.CustomerCountry,
            City            = order.CustomerCity,
            PostalCode      = order.CustomerPostalCode,
            LifecycleStage  = LifecycleStages.Lead,
            IsActive        = true,
            CreatedAt       = now,
            UpdatedAt       = now,
        };
    }
}
