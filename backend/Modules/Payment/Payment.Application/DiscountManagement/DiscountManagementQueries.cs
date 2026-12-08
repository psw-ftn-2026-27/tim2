using Exploration.Contracts;
using Payment.Application.Discounts;

namespace Payment.Application.DiscountManagement;

public sealed class DiscountManagementQueries
{
    private readonly IDiscountRepository _discountRepository;
    private readonly IExplorationApi _explorationApi;

    public DiscountManagementQueries(IDiscountRepository discountRepository, IExplorationApi explorationApi)
    {
        _discountRepository = discountRepository;
        _explorationApi = explorationApi;
    }

    // The status is derived by the aggregate from today's date, so the owner's discounts are loaded
    // through the repository instead of being projected in SQL; an owner has only a handful of them.
    public async Task<List<DiscountDto>> GetMyDiscountsAsync(Guid ownerId)
    {
        var discounts = await _discountRepository.GetByOwnerAsync(ownerId);
        var tours = await _explorationApi.GetPublishedToursByAuthorAsync(ownerId);
        var tourNames = tours.ToDictionary(tour => tour.TourId, tour => tour.Name);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return discounts
            .OrderBy(discount => discount.StartsOn)
            .Select(discount => new DiscountDto(
                discount.Id,
                discount.Percent,
                discount.StartsOn,
                discount.EndsOn,
                discount.EndedOn,
                discount.Status(today),
                discount.Products
                    .Select(product => new DiscountProductDto(product.EntityId, tourNames.GetValueOrDefault(product.EntityId, string.Empty)))
                    .ToList()))
            .ToList();
    }
}
