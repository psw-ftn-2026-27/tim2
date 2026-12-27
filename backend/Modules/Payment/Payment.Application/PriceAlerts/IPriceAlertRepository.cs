using Payment.Domain.PriceAlerts;

namespace Payment.Application.PriceAlerts;

public interface IPriceAlertRepository
{
    Task<PriceAlert?> GetByIdAsync(Guid id);

    Task<int> CountByUserAsync(Guid userId);

    void Add(PriceAlert alert);

    void Remove(PriceAlert alert);
}
