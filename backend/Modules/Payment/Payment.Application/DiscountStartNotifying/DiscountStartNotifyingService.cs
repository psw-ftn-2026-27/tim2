using Exploration.Contracts;
using Notifications.Contracts;
using Payment.Application.Discounts;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Discounts;

namespace Payment.Application.DiscountStartNotifying;

// A command run by the module's periodic job, not by a user. The discounts are marked before anything
// is sent, so a notification can be lost if the server stops in between, but never sent twice.
public sealed class DiscountStartNotifyingService
{
    private readonly IDiscountRepository _discountRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;
    private readonly INotificationsApi _notificationsApi;

    public DiscountStartNotifyingService(
        IDiscountRepository discountRepository,
        IShoppingCartRepository cartRepository,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi,
        INotificationsApi notificationsApi)
    {
        _discountRepository = discountRepository;
        _cartRepository = cartRepository;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
        _notificationsApi = notificationsApi;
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
