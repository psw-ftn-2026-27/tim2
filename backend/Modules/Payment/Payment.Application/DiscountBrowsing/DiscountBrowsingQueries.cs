using Exploration.Contracts;
using Payment.Application.Discounts;

namespace Payment.Application.DiscountBrowsing;

public sealed class DiscountBrowsingQueries
{
    private readonly IDiscountRepository _discountRepository;
    private readonly IExplorationApi _explorationApi;

    public DiscountBrowsingQueries(IDiscountRepository discountRepository, IExplorationApi explorationApi)
    {
        _discountRepository = discountRepository;
        _explorationApi = explorationApi;
    }

    // Every tour that is on discount today, with the biggest discount first. A tour that is no
    // longer published is left out, because it cannot be bought.
    public async Task<List<DiscountedTourDto>> GetDiscountedToursAsync()
    {
        var discounts = await _discountRepository.GetActiveAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        var tours = new List<DiscountedTourDto>();
        foreach (var discount in discounts)
        {
            foreach (var product in discount.Products)
            {
                var tour = await _explorationApi.GetPublishedTourAsync(product.EntityId);
                if (tour is not null)
                {
                    tours.Add(new DiscountedTourDto(tour.TourId, tour.Name, tour.Price, discount.Apply(tour.Price), discount.Percent));
                }
            }
        }

        return tours
            .OrderByDescending(tour => tour.Percent)
            .ThenBy(tour => tour.Name)
            .ToList();
    }
}
