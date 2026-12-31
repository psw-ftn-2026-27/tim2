using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.CartPurchasing;
using Payment.Domain.GiftCards;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.CartPurchasing;

public class CartPurchasingCommandTests : BaseIntegrationTest
{
    public CartPurchasingCommandTests(PaymentApiFactory factory) : base(factory) { }

    // Both tours in the wealthy buyer's cart are by the second explorer, so they get one notification per tour.
    [Fact]
    public async Task Purchasing_the_cart_leaves_the_author_a_notification_for_each_of_their_tours_bought()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var seededCart = ShoppingCartSeed.WealthyBuyersCartWithGalleryAndFortress;
        var author = TourSeed.PublishedCheapGallery.AuthorId;
        var before = await NotificationsOfAsync(author);

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var received = (await NotificationsOfAsync(author))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().BeEquivalentTo(seededCart.Items.Select(item => new
        {
            Type = "TourPurchase",
            Text = $"An explorer bought your tour {item.Name}.",
            Link = "/payment/sales-analytics",
        }));
    }

    [Fact]
    public async Task Rejected_purchase_leaves_the_author_no_notification()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var author = TourSeed.PublishedCheapGallery.AuthorId;
        var before = await NotificationsOfAsync(author);

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await NotificationsOfAsync(author)).Should().HaveSameCount(before);
    }

    [Fact]
    public async Task Purchasing_the_cart_empties_it_charges_the_wallet_and_creates_a_token_for_each_item()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var seededCart = ShoppingCartSeed.WealthyBuyersCartWithGalleryAndFortress;
        int balance;
        int tokenCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance();
            tokenCount = arrangeContext.TourPurchaseTokens.Count(token => token.BuyerId == WalletSeed.WealthyBuyer);
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WalletSeed.WealthyBuyer).Items.Should().BeEmpty();
        assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer)
            .Balance().Should().Be(balance - seededCart.TotalPrice());
        var tokens = assertContext.TourPurchaseTokens.Where(token => token.BuyerId == WalletSeed.WealthyBuyer).ToList();
        tokens.Should().HaveCount(tokenCount + seededCart.Items.Count);
        tokens.Select(token => token.TourId).Should().Contain(seededCart.Items.Select(item => item.EntityId));
    }

    [Fact]
    public async Task Purchasing_a_tour_the_buyer_has_refunded_buys_it_again_and_keeps_the_refunded_purchase()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var refunded = TourPurchaseTokenSeed.WealthyBuyersRefundedGallery;

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var galleryPurchases = assertContext.TourPurchaseTokens
            .Where(token => token.BuyerId == WalletSeed.WealthyBuyer && token.TourId == refunded.TourId)
            .ToList();
        galleryPurchases.Should().ContainSingle(token => token.Id == refunded.Id && token.RefundedAt != null);
        galleryPurchases.Should().ContainSingle(token => token.RefundedAt == null);
    }

    // The third explorer's cart costs the discounted Synagogue and the Gallery, and comes on top of the
    // 2320 EC already spent today: the Month plan goes over 80 %, the Weekend plan over its amount and
    // the roomy plan stays within its budget.
    [Fact]
    public async Task Purchasing_the_cart_tells_the_buyer_of_a_plan_it_takes_over_eighty_percent()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var plan = BudgetPlanSeed.ThirdExplorerHalfSpentPlan;
        var before = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Where(notification => before.All(old => old.Id != notification.Id))
            .Should().ContainSingle(notification => notification.Link == $"/payment/budget-plans/{plan.Id}")
            .Which.Should().BeEquivalentTo(new
            {
                Type = "Budget",
                Title = "Budget plan near its limit",
                Text = $"You have spent {SpentAfterThirdExplorersCart()} of the {plan.Amount} EC in your plan {plan.Name}.",
            });
    }

    [Fact]
    public async Task Purchasing_the_cart_tells_the_buyer_of_a_plan_it_takes_over_its_amount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var plan = BudgetPlanSeed.ThirdExplorerNearlySpentPlan;
        var before = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Where(notification => before.All(old => old.Id != notification.Id))
            .Should().ContainSingle(notification => notification.Link == $"/payment/budget-plans/{plan.Id}")
            .Which.Should().BeEquivalentTo(new
            {
                Type = "Budget",
                Title = "Budget plan exceeded",
                Text = $"You have spent {SpentAfterThirdExplorersCart()} of the {plan.Amount} EC in your plan {plan.Name}.",
            });
    }

    [Fact]
    public async Task Purchasing_the_cart_tells_the_buyer_nothing_of_a_plan_it_leaves_within_its_budget()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var plan = BudgetPlanSeed.ThirdExplorerRoomyPlan;

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Should().NotContain(notification => notification.Link == $"/payment/budget-plans/{plan.Id}");
    }

    [Fact]
    public async Task Purchasing_a_tour_on_an_active_discount_charges_the_discounted_price_and_records_it_as_the_price_paid()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var synagogue = ProductSeed.Synagogue;
        var gallery = ProductSeed.CheapGallery;
        var discount = DiscountSeed.SecondExplorerActiveSynagogue;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.ThirdExplorer).Balance();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.ThirdExplorer)
            .Balance().Should().Be(balance - discount.Apply(synagogue.Price) - gallery.Price);
        var purchase = assertContext.TourPurchaseTokens
            .Single(token => token.BuyerId == WellKnownUsers.ThirdExplorer && token.TourId == synagogue.EntityId);
        purchase.Price.Should().Be(discount.Apply(synagogue.Price));
        purchase.IsReducedPrice.Should().BeTrue();
    }

    [Fact]
    public async Task Purchasing_without_enough_EC_is_rejected_and_the_cart_the_balance_and_the_tokens_stay_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int itemCount;
        int balance;
        int tokenCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            itemCount = arrangeContext.ShoppingCarts.Single(cart => cart.BuyerId == WellKnownUsers.Explorer).Items.Count;
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.Explorer).Balance();
            tokenCount = arrangeContext.TourPurchaseTokens.Count();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WellKnownUsers.Explorer).Items.Should().HaveCount(itemCount);
        assertContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.Explorer).Balance().Should().Be(balance);
        assertContext.TourPurchaseTokens.Count().Should().Be(tokenCount);
    }

    [Fact]
    public async Task Purchasing_a_cart_with_a_tour_archived_in_the_meantime_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WalletSeed.BuyerOfArchivedTour, "explorer");
        int itemCount;
        int balance;
        int tokenCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            itemCount = arrangeContext.ShoppingCarts.Single(cart => cart.BuyerId == WalletSeed.BuyerOfArchivedTour).Items.Count;
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.BuyerOfArchivedTour).Balance();
            tokenCount = arrangeContext.TourPurchaseTokens.Count();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WalletSeed.BuyerOfArchivedTour).Items.Should().HaveCount(itemCount);
        assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.BuyerOfArchivedTour).Balance().Should().Be(balance);
        assertContext.TourPurchaseTokens.Count().Should().Be(tokenCount);
    }

    [Fact]
    public async Task Purchasing_the_cart_with_a_gift_card_empties_it_charges_the_wallet_only_for_the_rest_and_uses_the_gift_card()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var seededCart = ShoppingCartSeed.WealthyBuyersCartWithGalleryAndFortress;
        var giftCard = GiftCardSeed.SecondExplorerToWealthyBuyer;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(giftCard.Id, null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WalletSeed.WealthyBuyer).Items.Should().BeEmpty();
        assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer)
            .Balance().Should().Be(balance - (seededCart.TotalPrice() - giftCard.Amount));
        assertContext.GiftCards.Single(card => card.Id == giftCard.Id)
            .CurrentStatus(DateTime.UtcNow).Should().Be(GiftCardStatus.Used);
    }

    [Fact]
    public async Task Purchasing_with_a_gift_card_without_enough_EC_for_the_rest_is_rejected_and_the_gift_card_stays_unused()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var giftCard = GiftCardSeed.SecondExplorerToExplorer;
        int itemCount;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            itemCount = arrangeContext.ShoppingCarts.Single(cart => cart.BuyerId == WellKnownUsers.Explorer).Items.Count;
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.Explorer).Balance();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(giftCard.Id, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WellKnownUsers.Explorer).Items.Should().HaveCount(itemCount);
        assertContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.Explorer).Balance().Should().Be(balance);
        assertContext.GiftCards.Single(card => card.Id == giftCard.Id)
            .CurrentStatus(DateTime.UtcNow).Should().Be(GiftCardStatus.Valid);
    }

    [Fact]
    public async Task Purchasing_with_a_gift_card_sent_to_someone_else_is_rejected_and_the_cart_the_balance_and_the_gift_card_stay_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var giftCard = GiftCardSeed.SecondExplorerToThirdExplorer;
        int itemCount;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            itemCount = arrangeContext.ShoppingCarts.Single(cart => cart.BuyerId == WellKnownUsers.Explorer).Items.Count;
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.Explorer).Balance();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(giftCard.Id, null));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WellKnownUsers.Explorer).Items.Should().HaveCount(itemCount);
        assertContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.Explorer).Balance().Should().Be(balance);
        assertContext.GiftCards.Single(card => card.Id == giftCard.Id)
            .CurrentStatus(DateTime.UtcNow).Should().Be(GiftCardStatus.Valid);
    }

    [Fact]
    public async Task Purchasing_with_a_coupon_charges_the_wallet_the_lowered_price_records_the_coupon_on_the_discounted_tour_and_leaves_the_coupon_the_same()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var seededCart = ShoppingCartSeed.WealthyBuyersCartWithGalleryAndFortress;
        var coupon = CouponSeed.SecondExplorerAllToursCoupon;
        var discountedTour = ProductSeed.ModeratelyPricedFortress;
        var discount = discountedTour.Price * coupon.Percent / 100;
        var cartTourIds = seededCart.Items.Select(item => item.EntityId).ToList();
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, coupon.Code));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer)
            .Balance().Should().Be(balance - (seededCart.TotalPrice() - discount));
        var tokens = assertContext.TourPurchaseTokens
            .Where(token => token.BuyerId == WalletSeed.WealthyBuyer && cartTourIds.Contains(token.TourId) && token.RefundedAt == null)
            .ToList();
        tokens.Select(token => (token.TourId, token.CouponCode, token.CouponDiscount)).Should().BeEquivalentTo(
            seededCart.Items.Select(item => item.EntityId == discountedTour.EntityId
                ? (item.EntityId, coupon.Code, (int?)discount)
                : (item.EntityId, (string?)null, (int?)null)));
        assertContext.Coupons.Single(stored => stored.Id == coupon.Id).Should().BeEquivalentTo(new
        {
            coupon.Code,
            coupon.Percent,
            coupon.ExpiresOn,
            coupon.OwnerId,
            coupon.ProductEntityId
        });
    }

    [Fact]
    public async Task Purchasing_with_an_expired_coupon_is_rejected_and_the_cart_and_the_balance_stay_the_same()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var coupon = CouponSeed.SecondExplorerExpiredAllToursCoupon;
        int itemCount;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            itemCount = arrangeContext.ShoppingCarts.Single(cart => cart.BuyerId == WalletSeed.WealthyBuyer).Items.Count;
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance();
        }

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, coupon.Code));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.ShoppingCarts.Single(cart => cart.BuyerId == WalletSeed.WealthyBuyer).Items.Should().HaveCount(itemCount);
        assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance().Should().Be(balance);
    }

    [Fact]
    public async Task Purchasing_without_a_cart_is_rejected_and_creates_no_wallet()
    {
        var buyerId = Guid.NewGuid();
        var client = Factory.CreateClientFor(buyerId, "explorer");

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wallets.Any(wallet => wallet.UserId == buyerId).Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_purchase_a_cart()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_purchase_a_cart()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync("/api/payment/shopping/cart/purchase", new PurchaseCartDto(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static int SpentAfterThirdExplorersCart()
    {
        return BudgetPlanSeed.ThirdExplorerSpentToday
            + DiscountSeed.SecondExplorerActiveSynagogue.Apply(ProductSeed.Synagogue.Price)
            + ProductSeed.CheapGallery.Price;
    }
}
