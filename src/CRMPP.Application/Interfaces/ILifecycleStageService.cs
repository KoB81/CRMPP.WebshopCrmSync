using CRMPP.Domain.Entities;

namespace CRMPP.Application.Interfaces;

public interface ILifecycleStageService
{
    /// <summary>
    /// Derives the customer's lifecycle stage from their current metrics.
    /// Thresholds are controlled by <c>LifecycleStageOptions</c> in configuration.
    /// <para>Assumes <c>TotalOrders</c>, <c>NetRevenue</c>, and <c>LastOrderAt</c> are already up-to-date.</para>
    /// </summary>
    string Calculate(Customer customer);
}
