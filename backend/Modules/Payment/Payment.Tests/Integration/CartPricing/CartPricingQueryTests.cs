using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Domain.GiftCards;
using Payment.Application.CartPricing;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.CartPricing;

public class CartPricingQueryTests : BaseIntegrationTest
{
    public CartPricingQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_the_new_total_and_the_forfeited_part_of_their_own_gift_card()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var totalPrice = ShoppingCartSeed.ExplorersCartWithGalleryAndFortress.TotalPrice();
        var giftCard = GiftCardSeed.SecondExplorerToExplorer;
        var discount = Math.Min(giftCard.Amount, totalPrice);

        var cart = await client.GetFromJsonAsync<CartWithGiftCardDto>($"/api/payment/shopping/cart/gift-cards/{giftCard.Id}", JsonOptions);

        cart.Should().BeEquivalentTo(new CartWithGiftCardDto(totalPrice, discount, totalPrice - discount, giftCard.Amount - discount));
    }

    public static TheoryData<Guid> GiftCardsThatCannotBeUsed => new()
    {
        GiftCardSeed.SecondExplorerToExplorerUsed.Id,
        GiftCardSeed.SecondExplorerToExplorerExpired.Id,
    };

    [Fact]
    public async Task Explorer_sees_the_gift_card_discount_on_the_total_already_lowered_by_the_coupon()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var coupon = CouponSeed.SecondExplorerAllToursCoupon;
        var couponDiscount = ProductSeed.ModeratelyPricedFortress.Price * coupon.Percent / 100;
        var totalPrice = ShoppingCartSeed.ExplorersCartWithGalleryAndFortress.TotalPrice() - couponDiscount;
        var giftCard = GiftCardSeed.SecondExplorerToExplorer;
        var discount = Math.Min(giftCard.Amount, totalPrice);

        var cart = await client.GetFromJsonAsync<CartWithGiftCardDto>(
            $"/api/payment/shopping/cart/gift-cards/{giftCard.Id}?couponCode={coupon.Code}", JsonOptions);

        cart.Should().BeEquivalentTo(new CartWithGiftCardDto(totalPrice, discount, totalPrice - discount, giftCard.Amount - discount));
    }

    [Theory]
    [MemberData(nameof(GiftCardsThatCannotBeUsed))]
    public async Task Explorer_does_not_see_a_new_total_for_a_used_or_expired_gift_card(Guid giftCardId)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/payment/shopping/cart/gift-cards/{giftCardId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Explorer_does_not_see_the_discount_of_a_gift_card_sent_to_someone_else()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/payment/shopping/cart/gift-cards/{GiftCardSeed.SecondExplorerToThirdExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Explorer_sees_the_tour_the_coupon_discounts_the_discount_and_the_new_total()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var totalPrice = ShoppingCartSeed.ExplorersCartWithGalleryAndFortress.TotalPrice();
        var coupon = CouponSeed.SecondExplorerAllToursCoupon;
        var discountedTour = ProductSeed.ModeratelyPricedFortress;
        var discount = discountedTour.Price * coupon.Percent / 100;

        var cart = await client.GetFromJsonAsync<CartWithCouponDto>($"/api/payment/shopping/cart/coupons/{coupon.Code}", JsonOptions);

        cart.Should().BeEquivalentTo(new CartWithCouponDto(discountedTour.EntityId, discountedTour.Name, discount, totalPrice - discount));
    }

    [Fact]
    public async Task Coupon_discounts_the_tour_at_its_price_after_the_discount_of_the_day()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var coupon = CouponSeed.SecondExplorerAllToursCoupon;
        var discountedTour = ProductSeed.Synagogue;
        var priceOfTheDay = DiscountSeed.SecondExplorerActiveSynagogue.Apply(discountedTour.Price);
        var couponDiscount = priceOfTheDay * coupon.Percent / 100;
        var totalOfTheDay = priceOfTheDay + ProductSeed.CheapGallery.Price;

        var cart = await client.GetFromJsonAsync<CartWithCouponDto>($"/api/payment/shopping/cart/coupons/{coupon.Code}", JsonOptions);

        cart.Should().BeEquivalentTo(new CartWithCouponDto(discountedTour.EntityId, discountedTour.Name, couponDiscount, totalOfTheDay - couponDiscount));
    }

    [Fact]
    public async Task Explorer_sees_the_discount_for_a_coupon_code_typed_in_small_letters()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var coupon = CouponSeed.SecondExplorerAllToursCoupon;
        var discountedTour = ProductSeed.ModeratelyPricedFortress;

        var cart = await client.GetFromJsonAsync<CartWithCouponDto>($"/api/payment/shopping/cart/coupons/{coupon.Code.ToLowerInvariant()}", JsonOptions);

        cart!.TourId.Should().Be(discountedTour.EntityId);
    }

    [Fact]
    public async Task Explorer_does_not_see_a_discount_for_a_coupon_code_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/payment/shopping/cart/coupons/NOSUCHCD");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_cart_with_a_coupon()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/shopping/cart/coupons/NOSUCHCD");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_a_cart_with_a_coupon()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/payment/shopping/cart/coupons/NOSUCHCD");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_cart_with_a_gift_card()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/payment/shopping/cart/gift-cards/{GiftCardSeed.SecondExplorerToExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_a_cart_with_a_gift_card()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/payment/shopping/cart/gift-cards/{GiftCardSeed.SecondExplorerToExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
