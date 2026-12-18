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

    // The tours on discount today, biggest or smallest discount first and by name within the same
    // percent, one page at a time. A tour that is no longer published cannot be bought, so it is
    // left out before the page and the total are taken.
    public async Task<PageResult<DiscountedTourDto>> GetDiscountedToursAsync(bool biggestFirst, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var tours = await GetPublishedDiscountedToursAsync();
        var ordered = biggestFirst
            ? tours.OrderByDescending(tour => tour.DiscountPercent).ThenBy(tour => tour.Name)
            : tours.OrderBy(tour => tour.DiscountPercent).ThenBy(tour => tour.Name);

        return new PageResult<DiscountedTourDto>(ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), tours.Count);
    }

    // Each product is asked from Exploration one by one until its contract offers a lookup by
    // several IDs; a discount lasts at most two weeks, so the products on discount stay few.
    private async Task<List<DiscountedTourDto>> GetPublishedDiscountedToursAsync()
    {
        var tours = new List<DiscountedTourDto>();
        foreach (var discount in await _discountReadRepository.GetActiveAsync(DiscountCalendar.Today()))
        {
            var tour = await _explorationApi.GetPublishedTourAsync(discount.ProductEntityId);
            if (tour is not null)
            {
                tours.Add(new DiscountedTourDto(tour.TourId, tour.Name, tour.Price, discount.DiscountPercent, Discount.Apply(discount.DiscountPercent, tour.Price)));
            }
        }

        return tours;
    }
}
