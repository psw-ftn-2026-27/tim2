using Exploration.Contracts;
using Notifications.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlerts;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlerts;

namespace Payment.Application.PriceDropNotifying;

// Commands run by the module's periodic job, not by a user. Each marks what it tells about before it
// sends anything, so a notification can be lost if the server stops in between, but never sent twice.
public sealed class PriceDropNotifyingService
{
    private readonly IPriceAlertRepository _alertRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;
    private readonly INotificationsApi _notificationsApi;

    public PriceDropNotifyingService(
        IPriceAlertRepository alertRepository,
        IDiscountRepository discountRepository,
        IShoppingCartRepository cartRepository,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi,
        INotificationsApi notificationsApi)
    {
        _alertRepository = alertRepository;
        _discountRepository = discountRepository;
        _cartRepository = cartRepository;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
        _notificationsApi = notificationsApi;
    }

    // Triggers every active alert whose product costs less than its target today.
    public async Task NotifyAboutReachedAlertsAsync()
    {
        var alerts = await _alertRepository.GetActiveAsync();
        var discounts = await _discountRepository.GetActiveAsync(DiscountCalendar.Today());

        var reached = new List<(PriceAlert Alert, int Price)>();
        foreach (var productAlerts in alerts.GroupBy(alert => alert.ProductEntityId))
        {
            var tour = await _explorationApi.GetPublishedTourAsync(productAlerts.Key);
            if (tour is null)
            {
                continue;
            }

            var discount = discounts.FirstOrDefault(discount => discount.Includes(tour.TourId));
            var price = discount is null ? tour.Price : discount.Apply(tour.Price);
            reached.AddRange(productAlerts.Where(alert => alert.IsReachedBy(price)).Select(alert => (alert, price)));
        }

        foreach (var (alert, price) in reached)
        {
            alert.Trigger(price, DateTime.UtcNow);
        }
        await _unitOfWork.SaveChangesAsync();

        foreach (var (alert, price) in reached)
        {
            await _notificationsApi.SendAsync(
                alert.UserId,
                NotificationType.PriceDrop,
                "The price fell below yours",
                $"{alert.ProductName} now costs {price} EC, below your price of {alert.TargetPrice} EC.",
                $"/payment/cart/add/{alert.ProductEntityId}");
        }
    }

    // Tells the buyers about each discount that is on and has not been told about yet, whether it
    // started at midnight or its owner made it today.
    public async Task NotifyAboutStartedDiscountsAsync()
    {
        var discounts = (await _discountRepository.GetActiveAsync(DiscountCalendar.Today()))
            .Where(discount => discount.StartNoticeSentAt is null)
            .ToList();

        var discountedItems = new List<(Guid BuyerId, string Name, int Percent)>();
        foreach (var discount in discounts)
        {
            discountedItems.AddRange(await GetItemsInCartsAsync(discount));
            discount.MarkStartNoticeSent(DateTime.UtcNow);
        }
        await _unitOfWork.SaveChangesAsync();

        foreach (var item in discountedItems)
        {
            await _notificationsApi.SendAsync(
                item.BuyerId,
                NotificationType.PriceDrop,
                "A tour in your cart is on a discount",
                $"{item.Name} is now {item.Percent}% off.",
                "/payment/cart");
        }
    }

    // A tour that is no longer published cannot be bought, so its buyers are not told.
    private async Task<List<(Guid BuyerId, string Name, int Percent)>> GetItemsInCartsAsync(Discount discount)
    {
        var items = new List<(Guid BuyerId, string Name, int Percent)>();
        foreach (var product in discount.Products)
        {
            var tour = await _explorationApi.GetPublishedTourAsync(product.ProductEntityId);
            if (tour is null)
            {
                continue;
            }

            var carts = await _cartRepository.GetWithProductAsync(tour.TourId);
            items.AddRange(carts.Select(cart => (cart.BuyerId, tour.Name, discount.Percent)));
        }

        return items;
    }
}
