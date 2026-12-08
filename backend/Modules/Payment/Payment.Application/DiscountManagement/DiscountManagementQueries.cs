using Exploration.Contracts;
using Payment.Application.Discounts;

namespace Payment.Application.DiscountManagement;

public sealed class DiscountManagementQueries
{
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IExplorationApi _explorationApi;

    public DiscountManagementQueries(IDiscountReadRepository discountReadRepository, IExplorationApi explorationApi)
    {
        _discountReadRepository = discountReadRepository;
        _explorationApi = explorationApi;
    }

    // Names come from the owner's published tours, like for coupons, so a product whose tour
    // was archived since is listed without a name.
    public async Task<List<DiscountDto>> GetMyDiscountsAsync(Guid ownerId)
    {
        var discounts = await _discountReadRepository.GetByOwnerAsync(ownerId, DiscountCalendar.Today());
        var tours = await _explorationApi.GetPublishedToursByAuthorAsync(ownerId);
        var tourNames = tours.ToDictionary(tour => tour.TourId, tour => tour.Name);

        return discounts
            .Select(discount => discount with
            {
                Products = discount.Products
                    .Select(product => product with { Name = tourNames.GetValueOrDefault(product.ProductId, string.Empty) })
                    .ToList()
            })
            .ToList();
    }
}
