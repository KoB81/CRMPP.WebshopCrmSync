namespace CRMPP.Domain;

public static class OrderStatuses
{
    public const string Pending           = "pending";
    public const string Completed         = "completed";
    public const string PartiallyRefunded = "partially_refunded";
    public const string FullyRefunded     = "fully_refunded";
    public const string Cancelled         = "cancelled";
}
