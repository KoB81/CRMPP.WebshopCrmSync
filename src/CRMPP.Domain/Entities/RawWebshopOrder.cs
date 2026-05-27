namespace CRMPP.Domain.Entities;

/// <summary>
/// Stores the raw JSON payload received from the webshop API before processing.
/// Acts as a replayable import log — if normalization fails, the raw data is still here.
/// </summary>
public class RawWebshopOrder
{
    public Guid Id { get; set; }
    public string WebshopOrderId { get; set; } = string.Empty;

    /// <summary>Original JSON payload from the webshop API, stored as JSONB.</summary>
    public string Payload { get; set; } = string.Empty;

    public string SourceSystem { get; set; } = "webshop";
    public DateTime ReceivedAt { get; set; }

    /// <summary>Set when the raw record has been successfully processed into the orders table.</summary>
    public DateTime? ProcessedAt { get; set; }

    public Guid? SyncRunId { get; set; }
    public DateTime CreatedAt { get; set; }
}
