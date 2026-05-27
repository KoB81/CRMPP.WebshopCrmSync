namespace CRMPP.Domain;

public static class SyncStatuses
{
    public const string InProgress    = "in_progress";
    public const string Completed     = "completed";
    public const string Failed        = "failed";
    public const string PartialSuccess = "partial_success";
}

public static class CrmSyncStatuses
{
    public const string Pending   = "pending";
    public const string Running   = "running";
    public const string Synced    = "synced";
    public const string Failed    = "failed";
}

public static class MergeStatuses
{
    public const string Pending  = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Merged   = "merged";
}
