namespace CRMPP.Application.Options;

public class ReconciliationOptions
{
    public const string Section = "Reconciliation";

    /// <summary>When false, reconciliation checks are skipped entirely.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>When true, a reconciliation pass is run automatically at the end of each order sync run.</summary>
    public bool RunAfterSync { get; set; } = true;
}
