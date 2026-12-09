using Exploration.Contracts;
using Payment.Application.Coupons;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.Products;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Coupons;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.CartPricing;

// The new price of the cart with a coupon or a gift card, shown before the purchase. The prices of
// the day come from CartCheckout, the same rule the purchase uses, so a preview shows what the
// purchase will charge: the coupon discounts one tour at its price of the day, and the gift card the
// total lowered by the discounts and the coupon.
public sealed class CartPricingQueries
{
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly IProductRepository _productRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly CartCheckout _cartCheckout;
    private readonly IExplorationApi _explorationApi;

    public CartPricingQueries(
        IShoppingCartRepository cartRepository,
        IGiftCardRepository giftCardRepository,
        ICouponRepository couponRepository,
        IProductRepository productRepository,
        IDiscountRepository discountRepository,
        CartCheckout cartCheckout,
        IExplorationApi explorationApi)
    {
        _cartRepository = cartRepository;
        _giftCardRepository = giftCardRepository;
        _couponRepository = couponRepository;
        _productRepository = productRepository;
        _discountRepository = discountRepository;
        _cartCheckout = cartCheckout;
        _explorationApi = explorationApi;
    }

    public async Task<CartWithCouponDto> GetCartWithCouponAsync(Guid buyerId, string couponCode)
    {
        var cart = await _cartRepository.GetByBuyerIdAsync(buyerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of buyer {buyerId} does not exist.");
        }

        var items = await PricedTodayAsync(cart);
        var couponDiscount = await GetCouponDiscountAsync(couponCode, items);

        return new CartWithCouponDto(couponDiscount.EntityId, couponDiscount.Name, couponDiscount.Amount, items.Sum(item => item.Price) - couponDiscount.Amount);
    }

    public async Task<CartWithGiftCardDto> GetCartWithGiftCardAsync(Guid buyerId, Guid giftCardId, string? couponCode)
    {
        var giftCard = await _giftCardRepository.GetByIdAndRecipientAsync(giftCardId, buyerId);
        if (giftCard is null)
        {
            throw new NotFoundException($"Gift card {giftCardId} of buyer {buyerId} does not exist.");
        }

        giftCard.EnsureUsableBy(buyerId, DateTime.UtcNow);
        var cart = await _cartRepository.GetByBuyerIdAsync(buyerId);
        var items = cart is null ? [] : await PricedTodayAsync(cart);
        var totalPrice = items.Sum(item => item.Price);
        if (couponCode is not null)
        {
            var couponDiscount = await GetCouponDiscountAsync(couponCode, items);
            totalPrice -= couponDiscount.Amount;
        }
        var discount = giftCard.DiscountOn(totalPrice);

        return new CartWithGiftCardDto(totalPrice, discount, totalPrice - discount, giftCard.ForfeitedOn(totalPrice));
    }

    private async Task<List<OrderItem>> PricedTodayAsync(ShoppingCart cart)
    {
        var activeDiscounts = await _discountRepository.GetActiveAsync(DiscountCalendar.Today());

        return _cartCheckout.PricedToday(cart.Items, activeDiscounts);
    }

    private async Task<CouponDiscount> GetCouponDiscountAsync(string couponCode, IReadOnlyList<OrderItem> items)
    {
        var coupon = await _couponRepository.GetByCodeAsync(couponCode);
        if (coupon is null)
        {
            throw new NotFoundException($"Coupon {couponCode} does not exist.");
        }

        coupon.EnsureValidOn(DiscountCalendar.Today());
        var products = await _productRepository.GetByEntityIdsAsync(items.Select(item => item.EntityId).ToList());
        // Exploration is asked for the tour names only when they are needed for the rejection message.
        var couponTourNames = coupon.AppliesToAnyOf(items, products) ? [] : await GetCouponTourNamesAsync(coupon);
        return coupon.DiscountOn(items, products, couponTourNames);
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
