namespace CRMPP.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }
    public string WebshopOrderId { get; set; } = string.Empty;

    public Guid? CustomerId { get; set; }

    public string OrderStatus { get; set; } = OrderStatuses.Pending;
    public string Currency { get; set; } = string.Empty;

    // Amounts — all stored separately so we can report on each component
    public decimal SubtotalAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrossTotal { get; set; }
    public decimal RefundedTotal { get; set; }
    public decimal NetTotal { get; set; }

    // Payment
    public string? PaymentProvider { get; set; }
    public string? PaymentReference { get; set; }

    public string SourceSystem { get; set; } = "webshop";

    public DateTime OrderedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime ImportedAt { get; set; }

    public Guid? SyncRunId { get; set; }

    // Navigation
    public Customer? Customer { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}
