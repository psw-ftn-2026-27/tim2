using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;

namespace Payment.Application.Shopping;

public sealed class ShoppingQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IGiftCardReadRepository _giftCardReadRepository;
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly IExplorationApi _explorationApi;

    public ShoppingQueries(
        IShoppingCartReadRepository cartReadRepository,
        IDiscountReadRepository discountReadRepository,
        IGiftCardReadRepository giftCardReadRepository,
        IGiftCardRepository giftCardRepository,
        IExplorationApi explorationApi)
    {
        _cartReadRepository = cartReadRepository;
        _discountReadRepository = discountReadRepository;
        _giftCardReadRepository = giftCardReadRepository;
        _giftCardRepository = giftCardRepository;
        _explorationApi = explorationApi;
    }

    public async Task<TourOfferDto> GetTourOfferAsync(Guid tourId)
    {
        var tour = await _explorationApi.GetPublishedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {tourId} does not exist.");
        }

        var discount = await _discountReadRepository.GetActiveForProductAsync(tourId, DiscountCalendar.Today());
        if (discount is null)
        {
            return new TourOfferDto(tour.TourId, tour.Name, tour.Price, null, null);
        }

        return new TourOfferDto(tour.TourId, tour.Name, tour.Price, discount.DiscountPercent, Discount.Apply(discount.DiscountPercent, tour.Price));
    }

    // The cart keeps the price each tour had when it was added. A discount that applies today cuts
    // that price here, the same way the purchase will, so the cart shows what it would charge.
    public async Task<CartDto> GetCartAsync(Guid buyerId)
    {
        var cart = await _cartReadRepository.GetByBuyerIdAsync(buyerId);
        if (cart is null)
        {
            return new CartDto([], 0);
        }

        var discounts = await _discountReadRepository.GetActiveAsync(DiscountCalendar.Today());
        var items = cart.Items.Select(item => PricedToday(item, discounts)).ToList();

        return new CartDto(items, items.Sum(item => item.DiscountedPrice ?? item.Price));
    }

    public async Task<CartItemCountDto> GetCartItemCountAsync(Guid buyerId)
    {
        return new CartItemCountDto(await _cartReadRepository.CountItemsAsync(buyerId));
    }

    public Task<List<UsableGiftCardDto>> GetUsableGiftCardsAsync(Guid buyerId)
    {
        return _giftCardReadRepository.GetUsableByRecipientAsync(buyerId, DateTime.UtcNow);
    }

    // The gift card is applied to the total the cart would charge, so to the discounted prices.
    public async Task<CartWithGiftCardDto> GetCartWithGiftCardAsync(Guid buyerId, Guid giftCardId)
    {
        var giftCard = await _giftCardRepository.GetByIdAndRecipientAsync(giftCardId, buyerId);
        if (giftCard is null)
        {
            throw new NotFoundException($"Gift card {giftCardId} of buyer {buyerId} does not exist.");
        }

        giftCard.EnsureUsableBy(buyerId, DateTime.UtcNow);
        var cart = await GetCartAsync(buyerId);
        var discount = giftCard.DiscountOn(cart.TotalPrice);

        return new CartWithGiftCardDto(cart.TotalPrice, discount, cart.TotalPrice - discount, giftCard.ForfeitedOn(cart.TotalPrice));
    }

    private static CartItemDto PricedToday(CartItemDto item, List<ActiveDiscountDto> discounts)
    {
        var discount = discounts.FirstOrDefault(discount => discount.ProductEntityId == item.TourId);
        if (discount is null)
        {
            return item;
        }

        return item with { DiscountPercent = discount.DiscountPercent, DiscountedPrice = Discount.Apply(discount.DiscountPercent, item.Price) };
    }
}
