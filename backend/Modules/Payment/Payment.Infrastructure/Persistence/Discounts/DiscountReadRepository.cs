using Microsoft.EntityFrameworkCore;
using Payment.Application.DiscountManagement;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Discounts;

internal sealed class DiscountReadRepository : IDiscountReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public DiscountReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Product names are filled in by the queries class; the status mirrors Discount.Status:
    // a discount ended early no longer applies from the day it was ended.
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
                null))
            .ToListAsync();
    }

    // The page lists tours, so it is paged over products, not discounts. Products live in a JSON
    // column the database cannot unnest, so the active discounts are projected to their percent and
    // products in one query and the products are flattened, ordered and paged here; a discount lasts
    // at most two weeks, so the active ones stay few. Ties in the percent are ordered by product ID
    // so that paging stays stable; names live in another module.
    public async Task<PageResult<ActiveDiscountDto>> GetActiveAsync(DateOnly today, bool biggestFirst, int page, int pageSize)
    {
        var discounts = await ActiveOn(today)
            .AsNoTracking()
            .Select(discount => new { discount.Percent, discount.Products })
            .ToListAsync();
        var products = discounts
            .SelectMany(discount => discount.Products.Select(product => new ActiveDiscountDto(product.ProductEntityId, discount.Percent)))
            .ToList();
        var ordered = biggestFirst
            ? products.OrderByDescending(product => product.DiscountPercent).ThenBy(product => product.ProductEntityId)
            : products.OrderBy(product => product.DiscountPercent).ThenBy(product => product.ProductEntityId);

        return new PageResult<ActiveDiscountDto>(ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), products.Count);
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
