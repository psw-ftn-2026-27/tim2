using Payment.Domain.PriceAlerts;

namespace Payment.Application.PriceAlerts;

public interface IPriceAlertRepository
{
    Task<PriceAlert?> GetByIdAsync(Guid id);

    Task<int> CountActiveByUserAsync(Guid userId);

    Task<List<PriceAlert>> GetActiveAsync();

    void Add(PriceAlert alert);

    void Remove(PriceAlert alert);
}
