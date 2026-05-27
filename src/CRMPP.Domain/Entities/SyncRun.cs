namespace CRMPP.Domain.Entities;

/// <summary>
/// One row per scheduled or manual sync run.
/// <c>LastSuccessfulCursor</c> is used as the watermark for incremental sync —
/// the worker resumes from this timestamp on the next run.
/// </summary>
public class SyncRun
{
    public Guid Id { get; set; }
    public string SyncType { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string SyncStatus { get; set; } = SyncStatuses.InProgress;
    public int RecordsProcessed { get; set; }
    public int RecordsFailed { get; set; }

    /// <summary>
    /// Watermark: the latest successfully processed timestamp in this run.
    /// Used to resume incremental sync without re-fetching already-processed records.
    /// </summary>
    public DateTime? LastSuccessfulCursor { get; set; }

    public string? ErrorSummary { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<SyncFailure> Failures { get; set; } = new List<SyncFailure>();
}
