using Microsoft.EntityFrameworkCore;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;

namespace Payment.Infrastructure.Persistence.Discounts;

internal sealed class DiscountRepository : IDiscountRepository
{
    private readonly PaymentDbContext _dbContext;

    public DiscountRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Discount?> GetByIdAsync(Guid id)
    {
        return _dbContext.Discounts.FirstOrDefaultAsync(discount => discount.Id == id);
    }

    public Task<List<Discount>> GetByOwnerAsync(Guid ownerId)
    {
        return _dbContext.Discounts
            .Where(discount => discount.OwnerId == ownerId)
            .ToListAsync();
    }

    // The same condition as Discount.Status(today) == Active, written so the database filters the rows.
    public Task<List<Discount>> GetActiveAsync(DateOnly today)
    {
        return _dbContext.Discounts
            .Where(discount => discount.EndedOn == null && discount.StartsOn <= today && today <= discount.EndsOn)
            .ToListAsync();
    }

    public void Add(Discount discount)
    {
        _dbContext.Discounts.Add(discount);
    }

    public void Remove(Discount discount)
    {
        _dbContext.Discounts.Remove(discount);
    }
}
