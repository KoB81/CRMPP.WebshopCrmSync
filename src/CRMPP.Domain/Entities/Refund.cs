namespace CRMPP.Domain.Entities;

public class Refund
{
    public Guid Id { get; set; }
    public string WebshopRefundId { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public string? RefundReason { get; set; }
    public decimal RefundAmount { get; set; }
    public DateTime RefundedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Order Order { get; set; } = null!;
}
