using Payment.Domain.Discounts;

namespace Payment.Application.Discounts;

public interface IDiscountRepository
{
    Task<Discount?> GetByIdAsync(Guid id);

    Task<List<Discount>> GetByOwnerAsync(Guid ownerId);

    void Add(Discount discount);

    void Remove(Discount discount);
}
