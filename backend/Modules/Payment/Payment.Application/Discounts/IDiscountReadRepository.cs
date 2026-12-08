using Payment.Application.DiscountManagement;

namespace Payment.Application.Discounts;

public interface IDiscountReadRepository
{
    Task<List<DiscountDto>> GetByOwnerAsync(Guid ownerId, DateOnly today);
}
