using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Shared.Domain;

namespace Payment.Application.DiscountBrowsing;

public sealed class DiscountBrowsingQueries
{
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IExplorationApi _explorationApi;

    public DiscountBrowsingQueries(IDiscountReadRepository discountReadRepository, IExplorationApi explorationApi)
    {
        _discountReadRepository = discountReadRepository;
        _explorationApi = explorationApi;
    }

    // One page of the tours on discount today. A tour that is no longer published is left out,
    // because it cannot be bought. Each tour of the page is asked from Exploration one by one until
    // its contract offers a lookup by several IDs, so a page costs at most pageSize calls.
    public async Task<PageResult<DiscountedTourDto>> GetDiscountedToursAsync(bool biggestFirst, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var discounts = await _discountReadRepository.GetActiveAsync(DiscountCalendar.Today(), biggestFirst, page, pageSize);

        var tours = new List<DiscountedTourDto>();
        foreach (var discount in discounts.Items)
        {
            var tour = await _explorationApi.GetPublishedTourAsync(discount.ProductEntityId);
            if (tour is not null)
            {
                tours.Add(new DiscountedTourDto(tour.TourId, tour.Name, tour.Price, discount.DiscountPercent, Discount.Apply(discount.DiscountPercent, tour.Price)));
            }
        }

        return new PageResult<DiscountedTourDto>(tours, discounts.TotalCount);
    }
}
