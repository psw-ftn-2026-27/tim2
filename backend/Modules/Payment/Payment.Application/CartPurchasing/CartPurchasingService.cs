using Exploration.Contracts;
using Notifications.Contracts;
using Payment.Application.BudgetPlans;
using Payment.Application.Coupons;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.Products;
using Payment.Application.ShoppingCarts;
using Payment.Application.TourPurchaseTokens;
using Payment.Application.Wallets;
using Payment.Domain.BudgetPlans;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchaseTokens;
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
    private readonly IBudgetPlanRepository _planRepository;
    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly CartCheckout _cartCheckout;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;
    private readonly INotificationsApi _notificationsApi;

    public CartPurchasingService(
        IShoppingCartRepository cartRepository,
        IWalletRepository walletRepository,
        ITourPurchaseTokenRepository tokenRepository,
        IGiftCardRepository giftCardRepository,
        ICouponRepository couponRepository,
        IProductRepository productRepository,
        IDiscountRepository discountRepository,
        IBudgetPlanRepository planRepository,
        ITourPurchaseTokenReadRepository tokenReadRepository,
        CartCheckout cartCheckout,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi,
        INotificationsApi notificationsApi)
    {
        _cartRepository = cartRepository;
        _walletRepository = walletRepository;
        _tokenRepository = tokenRepository;
        _giftCardRepository = giftCardRepository;
        _couponRepository = couponRepository;
        _productRepository = productRepository;
        _discountRepository = discountRepository;
        _planRepository = planRepository;
        _tokenReadRepository = tokenReadRepository;
        _cartCheckout = cartCheckout;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
        _notificationsApi = notificationsApi;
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
        var publishedTours = await GetPublishedToursAsync(cart);
        var activeDiscounts = await _discountRepository.GetActiveAsync(DiscountCalendar.Today());
        var plans = await _planRepository.GetByTouristAsync(buyerId);
        var earlierPurchases = (await _tokenReadRepository.GetUnrefundedForBudgetAsync(buyerId))
            .Select(purchase => new BudgetPurchase(purchase.PurchasedAt, purchase.Price))
            .ToList();
        var wallet = await _walletRepository.GetByUserIdAsync(buyerId);
        if (wallet is null)
        {
            wallet = new Wallet(buyerId);
            _walletRepository.Add(wallet);
        }

        var tokens = _cartCheckout.Checkout(cart, wallet, publishedTours.Select(tour => tour.TourId).ToList(), activeDiscounts, giftCard, coupon, products, DateTime.UtcNow);
        foreach (var token in tokens)
        {
            _tokenRepository.Add(token);
        }
        await _unitOfWork.SaveChangesAsync();

        // Each author learns that one of their tours was bought, and the link leads to their earnings.
        foreach (var token in tokens)
        {
            var authorId = publishedTours.Single(tour => tour.TourId == token.TourId).AuthorId;
            await _notificationsApi.SendAsync(
                authorId,
                NotificationType.TourPurchase,
                "Your tour was bought",
                $"An explorer bought your tour {token.Name}.",
                "/payment/sales-analytics");
        }

        await NotifyReachedBudgetsAsync(buyerId, plans, earlierPurchases, tokens);
    }

    // The buyer learns of each plan the purchase took to 80 % of its amount or over it.
    private async Task NotifyReachedBudgetsAsync(Guid buyerId, List<BudgetPlan> plans, List<BudgetPurchase> earlierPurchases, List<TourPurchaseToken> tokens)
    {
        var newPurchases = tokens.Select(token => new BudgetPurchase(token.PurchasedAt, token.PriceAfterCoupon())).ToList();
        foreach (var plan in plans)
        {
            var usage = plan.UsageReachedBy(earlierPurchases, newPurchases);
            if (usage is null)
            {
                continue;
            }

            var spent = plan.Spent(earlierPurchases.Concat(newPurchases));
            var title = usage == BudgetUsage.Exceeded ? "Budget plan exceeded" : "Budget plan near its limit";
            await _notificationsApi.SendAsync(
                buyerId,
                NotificationType.Budget,
                title,
                $"You have spent {spent} of the {plan.Amount} EC in your plan {plan.Name}.",
                $"/payment/budget-plans/{plan.Id}");
        }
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

    // The tours of the cart that are still published, with their authors, who are notified of the purchase.
    private async Task<List<PublishedTourSummary>> GetPublishedToursAsync(ShoppingCart cart)
    {
        var publishedTours = new List<PublishedTourSummary>();
        foreach (var item in cart.Items)
        {
            var tour = await _explorationApi.GetPublishedTourAsync(item.EntityId);
            if (tour is not null)
            {
                publishedTours.Add(tour);
            }
        }
        return publishedTours;
    }
}
