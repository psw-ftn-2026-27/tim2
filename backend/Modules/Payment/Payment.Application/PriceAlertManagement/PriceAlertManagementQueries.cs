using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlerts;
using Payment.Domain.Discounts;
using Shared.Domain;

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
    // alerts of products no longer offered come last in each part. The order depends on Exploration's
    // prices, so the page is taken here and not in the database.
    public async Task<PageResult<PriceAlertDto>> GetMyAlertsAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var alerts = await _alertReadRepository.GetByUserAsync(userId);
        var discounts = await _discountReadRepository.GetActiveAsync(DiscountCalendar.Today());

        // Triggered alerts do not count towards the limit, so one tour can have many: it is asked for once.
        var pricedAlerts = new List<PriceAlertDto>();
        foreach (var productAlerts in alerts.GroupBy(alert => alert.ProductId))
        {
            var tour = await _explorationApi.GetPublishedTourAsync(productAlerts.Key);
            pricedAlerts.AddRange(productAlerts.Select(alert => tour is null ? alert : PricedToday(alert, tour.Price, discounts)));
        }

        var ordered = pricedAlerts
            .OrderBy(alert => alert.TriggeredAt is not null)
            .ThenBy(alert => alert.Difference is null)
            .ThenBy(alert => alert.Difference)
            .ThenBy(alert => alert.ProductName)
            .ThenBy(alert => alert.Id);

        return new PageResult<PriceAlertDto>(ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), pricedAlerts.Count);
    }

    private static PriceAlertDto PricedToday(PriceAlertDto alert, int regularPrice, List<ActiveDiscountDto> discounts)
    {
        var discount = discounts.FirstOrDefault(discount => discount.ProductEntityId == alert.ProductId);
        var currentPrice = discount is null ? regularPrice : Discount.Apply(discount.DiscountPercent, regularPrice);

        return alert with { CurrentPrice = currentPrice, Difference = currentPrice - alert.TargetPrice };
    }
}
