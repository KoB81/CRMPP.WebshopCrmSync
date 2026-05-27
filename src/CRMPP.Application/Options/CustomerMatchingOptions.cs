namespace CRMPP.Application.Options;

public class CustomerMatchingOptions
{
    public const string Section = "CustomerMatching";

    /// <summary>
    /// Score at or above this threshold causes automatic customer attachment (no new record created).
    /// Signals that reach this threshold: external_id (1.00), email (0.95), phone_name (0.90).
    /// </summary>
    public decimal AutoAttachThreshold { get; set; } = 0.90m;

    /// <summary>
    /// Score at or above this threshold but below <see cref="AutoAttachThreshold"/> causes a
    /// <c>CustomerMergeCandidate</c> to be created for human review. A new customer record
    /// is still created for the incoming order.
    /// Signals in this range: phone (0.75), name_postal (0.65).
    /// </summary>
    public decimal MergeCandidateMinimum { get; set; } = 0.65m;
}
