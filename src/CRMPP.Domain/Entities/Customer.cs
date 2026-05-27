namespace CRMPP.Domain.Entities;

public class Customer
{
    public Guid Id { get; set; }

    // Identity
    public string? PrimaryEmail { get; set; }
    public string? NormalizedEmail { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }

    // Contact
    public string? PhoneOriginal { get; set; }
    public string? PhoneNormalized { get; set; }

    // Location
    public string? CountryCode { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }

    // Lifecycle
    public string LifecycleStage { get; set; } = LifecycleStages.Lead;

    // Revenue metrics — kept current by the sync worker after every order import
    public int TotalOrders { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal NetRevenue { get; set; }
    public DateTime? FirstOrderAt { get; set; }
    public DateTime? LastOrderAt { get; set; }

    // CRM
    public DateTime? LastSyncedToCrmAt { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public ICollection<CustomerIdentity> Identities { get; set; } = new List<CustomerIdentity>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<CrmCustomer> CrmRecords { get; set; } = new List<CrmCustomer>();
    public ICollection<ReportingCustomerMetrics> Metrics { get; set; } = new List<ReportingCustomerMetrics>();
}
