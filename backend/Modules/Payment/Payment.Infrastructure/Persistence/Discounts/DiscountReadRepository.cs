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
                discount.EndedOn != null ? discount.EndedOn.Value.AddDays(-1) : discount.Period.EndsOn,
                null))
            .ToListAsync();
    }

    // Every product on discount today with the percent of its discount. Products live in a JSON
    // column: the database can search it (see GetActiveForProductAsync) but cannot unnest it, so the
    // active discounts are projected in one query and their products are flattened here. A discount
    // lasts at most two weeks, so the active ones stay few.
    public async Task<List<ActiveDiscountDto>> GetActiveAsync(DateOnly today)
    {
        var discounts = await ActiveOn(today)
            .AsNoTracking()
            .Select(discount => new { discount.Percent, discount.Products })
            .ToListAsync();

        return discounts
            .SelectMany(discount => discount.Products.Select(product => new ActiveDiscountDto(product.ProductEntityId, discount.Percent)))
            .ToList();
    }

    // A product is in at most one discount at a time, because overlapping discounts are rejected.
    public Task<ActiveDiscountDto?> GetActiveForProductAsync(Guid productEntityId, DateOnly today)
    {
        return ActiveOn(today)
            .Where(discount => discount.Products.Any(product => product.ProductEntityId == productEntityId))
            .Select(discount => new ActiveDiscountDto(productEntityId, discount.Percent))
            .FirstOrDefaultAsync();
    }

    // The same condition as Discount.Status(today) == Active, written so the database filters the rows:
    // started, not yet over, and not ended early on or before today.
    private IQueryable<Discount> ActiveOn(DateOnly today)
    {
        return _dbContext.Discounts
            .Where(discount => discount.Period.StartsOn <= today && today <= discount.Period.EndsOn
                && (discount.EndedOn == null || today < discount.EndedOn));
    }
}
