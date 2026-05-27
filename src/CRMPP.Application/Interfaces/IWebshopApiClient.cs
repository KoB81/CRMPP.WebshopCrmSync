using CRMPP.Application.Sync.Dtos;

namespace CRMPP.Application.Interfaces;

public interface IWebshopApiClient
{
    /// <summary>
    /// Fetches a page of orders. When <paramref name="updatedSince"/> is provided,
    /// only orders whose <c>updatedAt</c> timestamp is on or after that value are returned.
    /// Results are sorted by <c>updatedAt</c> ascending — the only stable sort for
    /// correct multi-page incremental sync.
    /// </summary>
    Task<PagedResult<WebshopOrderDto>> GetOrdersAsync(
        int page,
        int pageSize,
        DateTime? updatedSince = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches a page of refunds. When <paramref name="since"/> is provided,
    /// only refunds whose <c>refundDate</c> is on or after that value are returned.
    /// Results are sorted by <c>refundDate</c> ascending.
    /// </summary>
    Task<PagedResult<WebshopRefundDto>> GetRefundsAsync(
        int page,
        int pageSize,
        DateTime? since = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null if the customer does not exist in the webshop.</summary>
    Task<WebshopCustomerDto?> GetCustomerAsync(
        string webshopCustomerId,
        CancellationToken cancellationToken = default);
}
