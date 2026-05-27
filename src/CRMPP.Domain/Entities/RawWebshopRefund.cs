namespace CRMPP.Domain.Entities;

/// <summary>
/// Stores the raw JSON payload received from the webshop API for refunds.
/// </summary>
public class RawWebshopRefund
{
    public Guid Id { get; set; }
    public string WebshopRefundId { get; set; } = string.Empty;
    public string WebshopOrderId { get; set; } = string.Empty;

    /// <summary>Original JSON payload from the webshop API, stored as JSONB.</summary>
    public string Payload { get; set; } = string.Empty;

    public DateTime ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public Guid? SyncRunId { get; set; }
    public DateTime CreatedAt { get; set; }
}
