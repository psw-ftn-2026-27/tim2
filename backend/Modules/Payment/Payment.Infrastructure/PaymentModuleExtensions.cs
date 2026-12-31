using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application;
using Payment.Application.BudgetPlanning;
using Payment.Application.BudgetPlans;
using Payment.Application.BudgetRecommending;
using Payment.Application.BudgetTracking;
using Payment.Application.CartPricing;
using Payment.Application.CartPurchasing;
using Payment.Application.CouponManagement;
using Payment.Application.Coupons;
using Payment.Application.DiscountBrowsing;
using Payment.Application.DiscountManagement;
using Payment.Application.DiscountStartNotifying;
using Payment.Application.Discounts;
using Payment.Application.GiftCardExpiryNotifying;
using Payment.Application.GiftCardGifting;
using Payment.Application.GiftCards;
using Payment.Application.PriceAlertManagement;
using Payment.Application.PriceAlertNotifying;
using Payment.Application.PriceAlerts;
using Payment.Application.PriceHistoryViewing;
using Payment.Application.Products;
using Payment.Application.PurchaseRefunding;
using Payment.Application.PurchaseViewing;
using Payment.Application.SalesAnalytics;
using Payment.Application.Shopping;
using Payment.Application.ShoppingCarts;
using Payment.Application.TourPurchaseTokens;
using Payment.Application.WalletFunding;
using Payment.Application.Wallets;
using Payment.Application.WalletViewing;
using Payment.Contracts;
using Payment.Domain.BudgetPlans;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlerts;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchaseTokens;
using Payment.Infrastructure.PeriodicJobs;
using Payment.Infrastructure.Persistence;
using Payment.Infrastructure.Persistence.BudgetPlans;
using Payment.Infrastructure.Persistence.Coupons;
using Payment.Infrastructure.Persistence.Discounts;
using Payment.Infrastructure.Persistence.GiftCards;
using Payment.Infrastructure.Persistence.PriceAlerts;
using Payment.Infrastructure.Persistence.Products;
using Payment.Infrastructure.Persistence.ShoppingCarts;
using Payment.Infrastructure.Persistence.SalesAnalytics;
using Payment.Infrastructure.Persistence.TourPurchaseTokens;
using Payment.Infrastructure.Persistence.Wallets;
using Shared.Infrastructure;

namespace Payment.Infrastructure;

public static class PaymentModuleExtensions
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PaymentDbContext>(configuration, "payment");
        services.AddHostedService<PaymentModuleInitializer>();
        services.AddHostedService<PaymentNotificationsJob>();
        services.AddAutoMapper(mapper => mapper.AddProfile<PaymentMapperProfile>());

        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<PaymentDbContext>());
        services.AddScoped<IWalletReadRepository, WalletReadRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IShoppingCartRepository, ShoppingCartRepository>();
        services.AddScoped<IShoppingCartReadRepository, ShoppingCartReadRepository>();
        services.AddScoped<ITourPurchaseTokenRepository, TourPurchaseTokenRepository>();
        services.AddScoped<ITourPurchaseTokenReadRepository, TourPurchaseTokenReadRepository>();
        services.AddScoped<ISalesAnalyticsReadRepository, SalesAnalyticsReadRepository>();
        services.AddScoped<IGiftCardRepository, GiftCardRepository>();
        services.AddScoped<IGiftCardReadRepository, GiftCardReadRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<ICouponReadRepository, CouponReadRepository>();
        services.AddScoped<IDiscountRepository, DiscountRepository>();
        services.AddScoped<IDiscountReadRepository, DiscountReadRepository>();
        services.AddScoped<IPriceAlertRepository, PriceAlertRepository>();
        services.AddScoped<IPriceAlertReadRepository, PriceAlertReadRepository>();
        services.AddScoped<IBudgetPlanRepository, BudgetPlanRepository>();

        services.AddScoped<CartCheckout>();
        services.AddScoped<PurchaseRefund>();
        services.AddScoped<DiscountScheduling>();
        services.AddScoped<PriceAlertLimit>();
        services.AddScoped<BudgetAnalysis>();
        services.AddScoped<BudgetRecommendation>();

        services.AddScoped<WalletViewingQueries>();
        services.AddScoped<WalletFundingService>();
        services.AddScoped<WalletFundingQueries>();
        services.AddScoped<ShoppingService>();
        services.AddScoped<ShoppingQueries>();
        services.AddScoped<CartPricingQueries>();
        services.AddScoped<CartPurchasingService>();
        services.AddScoped<PurchaseViewingQueries>();
        services.AddScoped<PurchaseRefundingService>();
        services.AddScoped<GiftCardGiftingService>();
        services.AddScoped<GiftCardGiftingQueries>();
        services.AddScoped<CouponManagementService>();
        services.AddScoped<CouponManagementQueries>();
        services.AddScoped<DiscountManagementService>();
        services.AddScoped<DiscountManagementQueries>();
        services.AddScoped<DiscountBrowsingQueries>();
        services.AddScoped<SalesAnalyticsQueries>();
        services.AddScoped<PriceAlertManagementService>();
        services.AddScoped<PriceAlertManagementQueries>();
        services.AddScoped<PriceHistoryViewingQueries>();
        services.AddScoped<PriceAlertNotifyingService>();
        services.AddScoped<DiscountStartNotifyingService>();
        services.AddScoped<GiftCardExpiryNotifyingService>();
        services.AddScoped<BudgetPlanningService>();
        services.AddScoped<BudgetTrackingQueries>();
        services.AddScoped<BudgetRecommendingQueries>();

        services.AddScoped<IPaymentApi, PaymentApi>();

        return services;
    }
}
