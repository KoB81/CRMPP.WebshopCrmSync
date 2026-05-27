using System.Net.Http.Json;
using CRMPP.Application.Interfaces;
using CRMPP.Application.Sync.Dtos;
using Microsoft.Extensions.Logging;

namespace CRMPP.Infrastructure.ExternalClients.Webshop;

public class WebshopApiClient : IWebshopApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WebshopApiClient> _logger;

    public WebshopApiClient(HttpClient httpClient, ILogger<WebshopApiClient> logger)
    {
        _httpClient = httpClient;
        _logger     = logger;
    }

    public async Task<PagedResult<WebshopOrderDto>> GetOrdersAsync(
        int page,
        int pageSize,
        DateTime? updatedSince = null,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/webshop/orders?page={page}&pageSize={pageSize}";

        if (updatedSince.HasValue)
            url += $"&updatedSince={updatedSince.Value:O}";

        var response = await _httpClient.GetFromJsonAsync<WebshopOrdersResponse>(url, cancellationToken);

        if (response is null)
            return new PagedResult<WebshopOrderDto>([], 0, page, pageSize);

        var orders = response.Items.Select(o => new WebshopOrderDto(
            o.OrderId,
            o.CustomerId,
            o.CustomerEmail,
            o.CustomerFirstName,
            o.CustomerLastName,
            o.CustomerPhone,
            o.CustomerCountry,
            o.CustomerCity,
            o.CustomerPostalCode,
            o.Status,
            o.Currency,
            o.SubtotalAmount,
            o.ShippingAmount,
            o.DiscountAmount,
            o.TaxAmount,
            o.GrossTotal,
            o.RefundedTotal,
            o.NetTotal,
            o.PaymentProvider,
            o.PaymentReference,
            o.LineItems.Select(li => new WebshopLineItemDto(
                li.Sku, li.ProductName, li.Quantity, li.UnitPrice, li.TaxRate, li.LineTotal)),
            o.OrderedAt,
            o.UpdatedAt));

        return new PagedResult<WebshopOrderDto>(orders, response.TotalCount, page, pageSize);
    }

    public async Task<PagedResult<WebshopRefundDto>> GetRefundsAsync(
        int page,
        int pageSize,
        DateTime? since = null,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/webshop/refunds?page={page}&pageSize={pageSize}";

        if (since.HasValue)
            url += $"&since={since.Value:O}";

        var response = await _httpClient.GetFromJsonAsync<WebshopRefundsResponse>(url, cancellationToken);

        if (response is null)
            return new PagedResult<WebshopRefundDto>([], 0, page, pageSize);

        var refunds = response.Items.Select(r => new WebshopRefundDto(
            r.RefundId, r.OrderId, r.Amount, r.Reason, r.RefundDate));

        return new PagedResult<WebshopRefundDto>(refunds, response.TotalCount, page, pageSize);
    }

    public async Task<WebshopCustomerDto?> GetCustomerAsync(
        string webshopCustomerId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var c = await _httpClient.GetFromJsonAsync<WebshopCustomerResponse>(
                $"/api/webshop/customers/{webshopCustomerId}", cancellationToken);

            return c is null ? null
                : new WebshopCustomerDto(
                    c.CustomerId, c.Email, c.FirstName, c.LastName,
                    c.Phone, c.CountryCode, c.City, c.PostalCode);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    // -------------------------------------------------------------------------
    // Private response records — match the controller's JSON output field-for-field.
    // System.Text.Json uses case-insensitive matching by default, so camelCase
    // JSON properties bind correctly to PascalCase record constructor params.
    // -------------------------------------------------------------------------

    private record WebshopOrdersResponse(
        List<WebshopOrderResponse> Items,
        int TotalCount,
        int Page,
        int PageSize);

    private record WebshopOrderResponse(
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
        List<WebshopLineItemResponse> LineItems,
        DateTime OrderedAt,
        DateTime UpdatedAt);

    private record WebshopLineItemResponse(
        string  Sku,
        string  ProductName,
        int     Quantity,
        decimal UnitPrice,
        decimal TaxRate,
        decimal LineTotal);

    private record WebshopRefundsResponse(
        List<WebshopRefundResponse> Items,
        int TotalCount,
        int Page,
        int PageSize);

    private record WebshopRefundResponse(
        string   RefundId,
        string   OrderId,
        decimal  Amount,
        string?  Reason,
        DateTime RefundDate);

    private record WebshopCustomerResponse(
        string  CustomerId,
        string  Email,
        string  FirstName,
        string  LastName,
        string? Phone,
        string? CountryCode,
        string? City,
        string? PostalCode);
}
