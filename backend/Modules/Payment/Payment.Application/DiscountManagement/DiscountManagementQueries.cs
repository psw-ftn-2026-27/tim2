using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PurchaseViewing;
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

    // Which days count is the aggregate's to say, so the owner's discounts are loaded for it; the
    // purchases of their products over all those days are then read in one query and counted here.
    private async Task<Dictionary<Guid, DiscountSalesDto>> CountSalesAsync(Guid ownerId, DateOnly today)
    {
        var discounts = await _discountRepository.GetByOwnerAsync(ownerId);
        var comparisons = discounts
            .Select(discount => (Discount: discount, Comparison: discount.SalesComparison(today)))
            .Where(pair => pair.Comparison is not null)
            .ToList();
        if (comparisons.Count == 0)
        {
            return [];
        }

        var tourIds = comparisons.SelectMany(pair => pair.Discount.Products.Select(product => product.ProductEntityId)).Distinct().ToList();
        var from = comparisons.Min(pair => pair.Comparison!.Before.StartsOn);
        var to = comparisons.Max(pair => pair.Comparison!.During.EndsOn);
        var purchases = await _tokenReadRepository.GetPurchasesOfToursAsync(tourIds, from, to);

        return comparisons.ToDictionary(
            pair => pair.Discount.Id,
            pair => new DiscountSalesDto(
                CountPurchases(purchases, pair.Discount, pair.Comparison!.During),
                CountPurchases(purchases, pair.Discount, pair.Comparison.Before)));
    }

    private static int CountPurchases(List<PurchasedTourDto> purchases, Discount discount, DiscountPeriod period)
    {
        return purchases.Count(purchase =>
            discount.Products.Any(product => product.ProductEntityId == purchase.TourId)
            && period.Contains(DateOnly.FromDateTime(purchase.PurchasedAt)));
    }
}
