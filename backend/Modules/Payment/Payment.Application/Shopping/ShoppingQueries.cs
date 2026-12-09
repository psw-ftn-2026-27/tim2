using Exploration.Contracts;
using Payment.Application.Coupons;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;

namespace Payment.Application.Shopping;

public sealed class ShoppingQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IGiftCardReadRepository _giftCardReadRepository;
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly IExplorationApi _explorationApi;

    public ShoppingQueries(
        IShoppingCartReadRepository cartReadRepository,
        IDiscountReadRepository discountReadRepository,
        IGiftCardReadRepository giftCardReadRepository,
        IGiftCardRepository giftCardRepository,
        IShoppingCartRepository cartRepository,
        ICouponRepository couponRepository,
        IExplorationApi explorationApi)
    {
        _cartReadRepository = cartReadRepository;
        _discountReadRepository = discountReadRepository;
        _giftCardReadRepository = giftCardReadRepository;
        _giftCardRepository = giftCardRepository;
        _cartRepository = cartRepository;
        _couponRepository = couponRepository;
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

    public async Task<CartDto> GetCartAsync(Guid buyerId)
    {
        var cart = await _cartReadRepository.GetByBuyerIdAsync(buyerId);

        return cart ?? new CartDto([], 0);
    }

    public Task<List<UsableGiftCardDto>> GetUsableGiftCardsAsync(Guid buyerId)
    {
        return _giftCardReadRepository.GetUsableByRecipientAsync(buyerId, DateTime.UtcNow);
    }

    public async Task<CartWithCouponDto> GetCartWithCouponAsync(Guid buyerId, string couponCode)
    {
        var couponDiscount = await GetCouponDiscountAsync(buyerId, couponCode);
        var cart = await GetCartAsync(buyerId);

        return new CartWithCouponDto(couponDiscount.EntityId, couponDiscount.Name, couponDiscount.Amount, cart.TotalPrice - couponDiscount.Amount);
    }

    // The gift card discounts the total already lowered by the coupon, when one is given.
    public async Task<CartWithGiftCardDto> GetCartWithGiftCardAsync(Guid buyerId, Guid giftCardId, string? couponCode)
    {
        var giftCard = await _giftCardRepository.GetByIdAndRecipientAsync(giftCardId, buyerId);
        if (giftCard is null)
        {
            throw new NotFoundException($"Gift card {giftCardId} of buyer {buyerId} does not exist.");
        }

        giftCard.EnsureUsableBy(buyerId, DateTime.UtcNow);
        var cart = await GetCartAsync(buyerId);
        var totalPrice = cart.TotalPrice;
        if (couponCode is not null)
        {
            var couponDiscount = await GetCouponDiscountAsync(buyerId, couponCode);
            totalPrice -= couponDiscount.Amount;
        }
        var discount = giftCard.DiscountOn(totalPrice);

        return new CartWithGiftCardDto(totalPrice, discount, totalPrice - discount, giftCard.ForfeitedOn(totalPrice));
    }

    private async Task<CouponDiscount> GetCouponDiscountAsync(Guid buyerId, string couponCode)
    {
        var coupon = await _couponRepository.GetByCodeAsync(couponCode);
        if (coupon is null)
        {
            throw new NotFoundException($"Coupon {couponCode} does not exist.");
        }

        coupon.EnsureValidOn(DiscountCalendar.Today());
        var cart = await _cartRepository.GetByBuyerIdAsync(buyerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of buyer {buyerId} does not exist.");
        }

        var couponTourNames = await GetCouponTourNamesAsync(coupon);
        return coupon.DiscountOn(cart.Items, couponTourNames);
    }

    private async Task<List<string>> GetCouponTourNamesAsync(Coupon coupon)
    {
        if (coupon.ProductEntityId is null)
        {
            var tours = await _explorationApi.GetPublishedToursByAuthorAsync(coupon.OwnerId);
            return tours.Select(tour => tour.Name).ToList();
        }

        var tour = await _explorationApi.GetPublishedTourAsync(coupon.ProductEntityId.Value);
        return tour is null ? [] : [tour.Name];
    }
}
