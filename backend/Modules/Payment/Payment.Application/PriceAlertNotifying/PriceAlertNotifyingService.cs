using Exploration.Contracts;
using Notifications.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlerts;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlerts;

namespace Payment.Application.PriceAlertNotifying;

// A command run by the module's periodic job, not by a user. The alerts are triggered before anything
// is sent, so a notification can be lost if the server stops in between, but never sent twice.
public sealed class PriceAlertNotifyingService
{
    private readonly IPriceAlertRepository _alertRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;
    private readonly INotificationsApi _notificationsApi;

    public PriceAlertNotifyingService(
        IPriceAlertRepository alertRepository,
        IDiscountRepository discountRepository,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi,
        INotificationsApi notificationsApi)
    {
        _alertRepository = alertRepository;
        _discountRepository = discountRepository;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
        _notificationsApi = notificationsApi;
    }

    // Triggers every active alert whose product costs less than its target today.
    public async Task NotifyAboutReachedAlertsAsync()
    {
        var reachedAlerts = await GetReachedAlertsAsync();
        foreach (var (alert, price) in reachedAlerts)
        {
            alert.Trigger(price, DateTime.UtcNow);
        }
        await _unitOfWork.SaveChangesAsync();

        foreach (var (alert, price) in reachedAlerts)
        {
            await SendNotificationAsync(alert, price);
        }
    }

    // A tour that is no longer published cannot be bought, so its alerts stay as they are.
    private async Task<List<(PriceAlert Alert, int Price)>> GetReachedAlertsAsync()
    {
        var alerts = await _alertRepository.GetActiveAsync();
        var discounts = await _discountRepository.GetActiveAsync(DiscountCalendar.Today());

        var reachedAlerts = new List<(PriceAlert Alert, int Price)>();
        foreach (var productAlerts in alerts.GroupBy(alert => alert.ProductEntityId))
        {
            var tour = await _explorationApi.GetPublishedTourAsync(productAlerts.Key);
            if (tour is not null)
            {
                var price = PriceToday(tour, discounts);
                reachedAlerts.AddRange(productAlerts.Where(alert => alert.IsReachedBy(price)).Select(alert => (alert, price)));
            }
        }

        return reachedAlerts;
    }

    private static int PriceToday(PublishedTourSummary tour, List<Discount> discounts)
    {
        var discount = discounts.FirstOrDefault(discount => discount.Includes(tour.TourId));

        return discount is null ? tour.Price : discount.Apply(tour.Price);
    }

    private Task SendNotificationAsync(PriceAlert alert, int price)
    {
        return _notificationsApi.SendAsync(
            alert.UserId,
            NotificationType.PriceDrop,
            "The price fell below yours",
            $"{alert.ProductName} now costs {price} EC, below your price of {alert.TargetPrice} EC.",
            $"/payment/cart/add/{alert.ProductEntityId}");
    }
}
