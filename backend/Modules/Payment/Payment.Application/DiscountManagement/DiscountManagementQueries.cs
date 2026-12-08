using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.Discounts;

namespace Payment.Application.DiscountManagement;

public sealed class DiscountManagementQueries
{
    private readonly IDiscountRepository _discountRepository;
    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly IExplorationApi _explorationApi;

    public DiscountManagementQueries(
        IDiscountRepository discountRepository,
        ITourPurchaseTokenReadRepository tokenReadRepository,
        IExplorationApi explorationApi)
    {
        _discountRepository = discountRepository;
        _tokenReadRepository = tokenReadRepository;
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

        var dtos = new List<DiscountDto>();
        foreach (var discount in discounts.OrderBy(discount => discount.StartsOn))
        {
            var status = discount.Status(today);
            var sales = status == DiscountStatus.Ended ? await CountSalesAsync(discount) : null;
            var products = discount.Products
                .Select(product => new DiscountProductDto(product.EntityId, tourNames.GetValueOrDefault(product.EntityId, string.Empty)))
                .ToList();

            dtos.Add(new DiscountDto(discount.Id, discount.Percent, discount.StartsOn, discount.EndsOn, discount.EndedOn, status, products, sales?.During, sales?.Before));
        }

        return dtos;
    }

    // Purchases during the discount, and during the same number of days right before it started.
    private async Task<DiscountSales> CountSalesAsync(Discount discount)
    {
        var tourIds = discount.Products.Select(product => product.EntityId).ToList();
        var start = discount.StartsOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = start.AddDays(discount.DurationDays());
        var beforeStart = start.AddDays(-discount.DurationDays());

        var during = await _tokenReadRepository.CountAsync(tourIds, start, end);
        var before = await _tokenReadRepository.CountAsync(tourIds, beforeStart, start);

        return new DiscountSales(during, before);
    }

    private sealed record DiscountSales(int During, int Before);
}
