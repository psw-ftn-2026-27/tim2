using Payment.Application.DiscountManagement;

namespace Payment.Application.Discounts;

public interface IDiscountReadRepository
{
    Task<List<DiscountDto>> GetByOwnerAsync(Guid ownerId, DateOnly today);

    Task<List<ActiveDiscountDto>> GetActiveAsync(DateOnly today);

    Task<ActiveDiscountDto?> GetActiveForProductAsync(Guid productEntityId, DateOnly today);
}
