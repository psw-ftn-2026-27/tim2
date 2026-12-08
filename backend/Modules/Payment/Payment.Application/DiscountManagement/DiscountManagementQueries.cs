using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.Discounts;

namespace Payment.Application.DiscountManagement;

public sealed class DiscountManagementQueries
{
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly IExplorationApi _explorationApi;

    public DiscountManagementQueries(
        IDiscountReadRepository discountReadRepository,
        IDiscountRepository discountRepository,
        ITourPurchaseTokenReadRepository tokenReadRepository,
        IExplorationApi explorationApi)
    {
        _discountReadRepository = discountReadRepository;
        _discountRepository = discountRepository;
        _tokenReadRepository = tokenReadRepository;
        _explorationApi = explorationApi;
    }

    // Names come from the owner's published tours, like for coupons, so a product whose tour
    // was archived since is listed without a name.
    public async Task<List<DiscountDto>> GetMyDiscountsAsync(Guid ownerId)
    {
        var today = DiscountCalendar.Today();
        var discounts = await _discountReadRepository.GetByOwnerAsync(ownerId, today);
        var tours = await _explorationApi.GetPublishedToursByAuthorAsync(ownerId);
        var tourNames = tours.ToDictionary(tour => tour.TourId, tour => tour.Name);
        var sales = await CountSalesAsync(ownerId, today);

        return discounts
            .Select(discount => discount with
            {
                Products = discount.Products
                    .Select(product => product with { Name = tourNames.GetValueOrDefault(product.ProductId, string.Empty) })
                    .ToList(),
                Sales = sales.GetValueOrDefault(discount.Id)
            })
            .ToList();
    }

    // Which days count is the aggregate's to say, so the owner's discounts are loaded for it. The
    // purchases of each window are then counted in the database: two counts per ended discount,
    // each over at most two weeks of that discount's products.
    private async Task<Dictionary<Guid, DiscountSalesDto>> CountSalesAsync(Guid ownerId, DateOnly today)
    {
        var sales = new Dictionary<Guid, DiscountSalesDto>();
        foreach (var discount in await _discountRepository.GetByOwnerAsync(ownerId))
        {
            var comparison = discount.SalesComparison(today);
            if (comparison is null)
            {
                continue;
            }

            var tourIds = discount.Products.Select(product => product.ProductEntityId).ToList();
            sales[discount.Id] = new DiscountSalesDto(
                await _tokenReadRepository.CountPurchasesAsync(tourIds, comparison.During.StartsOn, comparison.During.EndsOn),
                await _tokenReadRepository.CountPurchasesAsync(tourIds, comparison.Before.StartsOn, comparison.Before.EndsOn));
        }

        return sales;
    }
}
