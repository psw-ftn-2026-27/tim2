using Payment.Application.DiscountManagement;
using Shared.Domain;

namespace Payment.Application.Discounts;

public interface IDiscountReadRepository
{
    Task<List<DiscountDto>> GetByOwnerAsync(Guid ownerId, DateOnly today);

    Task<PageResult<ActiveDiscountDto>> GetActiveAsync(DateOnly today, bool biggestFirst, int page, int pageSize);

    Task<ActiveDiscountDto?> GetActiveForProductAsync(Guid productEntityId, DateOnly today);
}
