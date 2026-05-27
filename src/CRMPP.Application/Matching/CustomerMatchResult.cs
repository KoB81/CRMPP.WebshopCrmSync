using CRMPP.Domain.Entities;

namespace CRMPP.Application.Matching;

/// <summary>
/// Returned by <c>ICustomerMatchingService.FindOrCreateAsync</c>.
/// Carries the resolved customer alongside the match context so the caller
/// can log, audit, or react to how the match was determined.
/// </summary>
public record CustomerMatchResult(
    /// <summary>The canonical customer record (existing or newly created).</summary>
    Customer Customer,

    /// <summary>
    /// Composite match score (0.00–1.00).
    /// 0.00 means no match signal was found and a new customer was created.
    /// </summary>
    decimal Score,

    /// <summary>
    /// The signal that produced the highest score.
    /// One of: external_id | email | phone_name | phone | name_postal | created
    /// </summary>
    string MatchedOn,

    /// <summary>True when a new <see cref="Customer"/> record was inserted.</summary>
    bool IsNewCustomer,

    /// <summary>
    /// True when a <c>CustomerMergeCandidate</c> was created because the score
    /// was above <c>MergeCandidateMinimum</c> but below <c>AutoAttachThreshold</c>.
    /// </summary>
    bool IsMergeCandidate
);
