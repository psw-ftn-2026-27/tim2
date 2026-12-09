using Exploration.Contracts;
using Payment.Application.Coupons;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.Products;
using Payment.Application.ShoppingCarts;
using Payment.Application.TourPurchaseTokens;
using Payment.Application.Wallets;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.CartPurchasing;

public sealed class CartPurchasingService
{
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly ITourPurchaseTokenRepository _tokenRepository;
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly IProductRepository _productRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly CartCheckout _cartCheckout;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;

    public CartPurchasingService(
        IShoppingCartRepository cartRepository,
        IWalletRepository walletRepository,
        ITourPurchaseTokenRepository tokenRepository,
        IGiftCardRepository giftCardRepository,
        ICouponRepository couponRepository,
        IProductRepository productRepository,
        IDiscountRepository discountRepository,
        CartCheckout cartCheckout,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi)
    {
        _cartRepository = cartRepository;
        _walletRepository = walletRepository;
        _tokenRepository = tokenRepository;
        _giftCardRepository = giftCardRepository;
        _couponRepository = couponRepository;
        _productRepository = productRepository;
        _discountRepository = discountRepository;
        _cartCheckout = cartCheckout;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
    }

    public async Task PurchaseAsync(Guid buyerId, PurchaseCartDto dto)
    {
        var cart = await _cartRepository.GetByBuyerIdAsync(buyerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of buyer {buyerId} does not exist.");
        }

        var giftCard = await GetGiftCardAsync(buyerId, dto.GiftCardId);
        var coupon = await GetCouponAsync(dto.CouponCode);
        // The products tell whom a coupon applies to, so they are needed only with a coupon.
        var products = coupon is null
            ? []
            : await _productRepository.GetByEntityIdsAsync(cart.Items.Select(item => item.EntityId).ToList());
        var publishedTourIds = await GetPublishedTourIdsAsync(cart);
        var activeDiscounts = await _discountRepository.GetActiveAsync(DiscountCalendar.Today());
        var wallet = await _walletRepository.GetByUserIdAsync(buyerId);
        if (wallet is null)
        {
            wallet = new Wallet(buyerId);
            _walletRepository.Add(wallet);
        }

        var tokens = _cartCheckout.Checkout(cart, wallet, publishedTourIds, activeDiscounts, giftCard, coupon, products, DateTime.UtcNow);
        foreach (var token in tokens)
        {
            _tokenRepository.Add(token);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<GiftCard?> GetGiftCardAsync(Guid buyerId, Guid? giftCardId)
    {
        if (giftCardId is null)
        {
            return null;
        }

        var giftCard = await _giftCardRepository.GetByIdAndRecipientAsync(giftCardId.Value, buyerId);
        if (giftCard is null)
        {
            throw new NotFoundException($"Gift card {giftCardId} of buyer {buyerId} does not exist.");
        }
        return giftCard;
    }

    private async Task<Coupon?> GetCouponAsync(string? couponCode)
    {
        if (couponCode is null)
        {
            return null;
        }

        var coupon = await _couponRepository.GetByCodeAsync(couponCode);
        if (coupon is null)
        {
            throw new NotFoundException($"Coupon {couponCode} does not exist.");
        }
        return coupon;
    }

    private async Task<List<Guid>> GetPublishedTourIdsAsync(ShoppingCart cart)
    {
        var publishedTourIds = new List<Guid>();
        foreach (var item in cart.Items)
        {
            var tour = await _explorationApi.GetPublishedTourAsync(item.EntityId);
            if (tour is not null)
            {
                publishedTourIds.Add(tour.TourId);
            }
        }
        return publishedTourIds;
    }
}
