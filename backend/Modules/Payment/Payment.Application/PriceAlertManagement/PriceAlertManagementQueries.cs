using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlerts;
using Payment.Domain.Discounts;

namespace Payment.Application.PriceAlertManagement;

public sealed class PriceAlertManagementQueries
{
    private readonly IPriceAlertReadRepository _alertReadRepository;
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IExplorationApi _explorationApi;

    public PriceAlertManagementQueries(
        IPriceAlertReadRepository alertReadRepository,
        IDiscountReadRepository discountReadRepository,
        IExplorationApi explorationApi)
    {
        _alertReadRepository = alertReadRepository;
        _discountReadRepository = discountReadRepository;
        _explorationApi = explorationApi;
    }

    // Active alerts before triggered ones, and among them those closest to their target first;
    // alerts of products no longer offered come last in each part.
    public async Task<List<PriceAlertDto>> GetMyAlertsAsync(Guid userId)
    {
        var alerts = await _alertReadRepository.GetByUserAsync(userId);
        var discounts = await _discountReadRepository.GetActiveAsync(DiscountCalendar.Today());

        // A user has at most ten active alerts, so asking Exploration tour by tour stays cheap.
        var pricedAlerts = new List<PriceAlertDto>();
        foreach (var alert in alerts)
        {
            var tour = await _explorationApi.GetPublishedTourAsync(alert.ProductId);
            pricedAlerts.Add(tour is null ? alert : PricedToday(alert, tour.Price, discounts));
        }

        return pricedAlerts
            .OrderBy(alert => alert.TriggeredAt is not null)
            .ThenBy(alert => alert.Difference is null)
            .ThenBy(alert => alert.Difference)
            .ThenBy(alert => alert.ProductName)
            .ToList();
    }

    private static PriceAlertDto PricedToday(PriceAlertDto alert, int regularPrice, List<ActiveDiscountDto> discounts)
    {
        var discount = discounts.FirstOrDefault(discount => discount.ProductEntityId == alert.ProductId);
        var currentPrice = discount is null ? regularPrice : Discount.Apply(discount.DiscountPercent, regularPrice);

        return alert with { CurrentPrice = currentPrice, Difference = currentPrice - alert.TargetPrice };
    }
}
