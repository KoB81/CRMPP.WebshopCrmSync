namespace CRMPP.Application.Sync.Dtos;

public record WebshopLineItemDto(
    string  Sku,
    string  ProductName,
    int     Quantity,
    decimal UnitPrice,
    decimal TaxRate,
    decimal LineTotal    // Quantity × UnitPrice (ex-VAT)
);

public record WebshopOrderDto(
    string  OrderId,
    string  CustomerId,
    string  CustomerEmail,
    string  CustomerFirstName,
    string  CustomerLastName,
    string? CustomerPhone,
    string? CustomerCountry,
    string? CustomerCity,
    string? CustomerPostalCode,

    string  Status,
    string  Currency,

    decimal SubtotalAmount,
    decimal ShippingAmount,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrossTotal,
    decimal RefundedTotal,
    decimal NetTotal,

    string? PaymentProvider,
    string? PaymentReference,

    IEnumerable<WebshopLineItemDto> LineItems,

    DateTime OrderedAt,
    DateTime UpdatedAt
);

public record WebshopRefundDto(
    string   RefundId,
    string   OrderId,
    decimal  Amount,
    string?  Reason,
    DateTime RefundDate
);

public record WebshopCustomerDto(
    string  CustomerId,
    string  Email,
    string  FirstName,
    string  LastName,
    string? Phone,
    string? CountryCode,
    string? City,
    string? PostalCode
);

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public bool HasNextPage => Page * PageSize < TotalCount;
}
