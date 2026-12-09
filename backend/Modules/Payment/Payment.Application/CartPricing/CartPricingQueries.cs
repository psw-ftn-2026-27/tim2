using Exploration.Contracts;
using Payment.Application.Coupons;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.Products;
using Payment.Application.Shopping;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Coupons;
using Shared.Domain.Exceptions;

namespace Payment.Application.CartPricing;

// The new price of the cart with a coupon or a gift card, shown before the purchase.
public sealed class CartPricingQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly IProductRepository _productRepository;
    private readonly IExplorationApi _explorationApi;

    public CartPricingQueries(
        IShoppingCartReadRepository cartReadRepository,
        IShoppingCartRepository cartRepository,
        IGiftCardRepository giftCardRepository,
        ICouponRepository couponRepository,
        IProductRepository productRepository,
        IExplorationApi explorationApi)
    {
        _cartReadRepository = cartReadRepository;
        _cartRepository = cartRepository;
        _giftCardRepository = giftCardRepository;
        _couponRepository = couponRepository;
        _productRepository = productRepository;
        _explorationApi = explorationApi;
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

        var products = await _productRepository.GetByEntityIdsAsync(cart.Items.Select(item => item.EntityId).ToList());
        // Exploration is asked for the tour names only when they are needed for the rejection message.
        var couponTourNames = coupon.AppliesToAnyOf(cart.Items, products) ? [] : await GetCouponTourNamesAsync(coupon);
        return coupon.DiscountOn(cart.Items, products, couponTourNames);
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

    private async Task<CartDto> GetCartAsync(Guid buyerId)
    {
        var cart = await _cartReadRepository.GetByBuyerIdAsync(buyerId);

        return cart ?? new CartDto([], 0);
    }
}
