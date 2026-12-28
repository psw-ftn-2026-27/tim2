using Payment.Application.PriceAlertManagement;

namespace Payment.Application.PriceAlerts;

public interface IPriceAlertReadRepository
{
    // Without the current price and the difference, which depend on Exploration's prices.
    Task<List<PriceAlertDto>> GetByUserAsync(Guid userId);
}
