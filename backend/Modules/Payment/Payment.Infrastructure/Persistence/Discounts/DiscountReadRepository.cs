using Microsoft.EntityFrameworkCore;
using Payment.Application.DiscountManagement;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;

namespace Payment.Infrastructure.Persistence.Discounts;

internal sealed class DiscountReadRepository : IDiscountReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public DiscountReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Product names are filled in by the queries class. The status and the last day mirror
    // Discount.Status and AppliedPeriod(): a discount ended early no longer applies from the day it was ended.
    public Task<List<DiscountDto>> GetByOwnerAsync(Guid ownerId, DateOnly today)
    {
        return _dbContext.Discounts
            .Where(discount => discount.OwnerId == ownerId)
            .OrderBy(discount => discount.Period.StartsOn)
            .Select(discount => new DiscountDto(
                discount.Id,
                discount.Percent,
                discount.Period.StartsOn,
                discount.Period.EndsOn,
                discount.EndedOn,
                discount.EndedOn != null && today >= discount.EndedOn || today > discount.Period.EndsOn
                    ? DiscountStatus.Ended
                    : today < discount.Period.StartsOn ? DiscountStatus.Scheduled : DiscountStatus.Active,
                discount.Products
                    .Select(product => new DiscountProductDto(product.ProductEntityId, string.Empty))
                    .ToList(),
                discount.EndedOn != null ? discount.EndedOn.Value.AddDays(-1) : discount.Period.EndsOn))
            .ToListAsync();
    }
}
