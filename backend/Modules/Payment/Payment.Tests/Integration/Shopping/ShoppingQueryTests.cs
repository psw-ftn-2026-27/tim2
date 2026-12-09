using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Domain.GiftCards;
using Payment.Application.Shopping;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Shopping;

public class ShoppingQueryTests : BaseIntegrationTest
{
    public ShoppingQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_only_their_own_items_and_their_total()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seededCart = ShoppingCartSeed.ExplorersCartWithGalleryAndFortress;

        var cart = await client.GetFromJsonAsync<CartDto>("/api/payment/shopping/cart", JsonOptions);

        cart!.Items.Select(item => (item.TourId, item.Name, item.Price)).Should()
            .BeEquivalentTo(seededCart.Items.Select(item => (item.EntityId, item.Name, item.Price)));
        cart.TotalPrice.Should().Be(seededCart.TotalPrice());
    }

    [Fact]
    public async Task Explorer_sees_how_many_items_are_in_their_cart()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var count = await client.GetFromJsonAsync<CartItemCountDto>("/api/payment/shopping/cart/count", JsonOptions);

        count!.Count.Should().Be(ShoppingCartSeed.ExplorersCartWithGalleryAndFortress.Items.Count);
    }

    [Fact]
    public async Task Explorer_without_a_cart_sees_no_items_in_it()
    {
        // An explorer who has never added anything, so no seed gives them a cart.
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        var count = await client.GetFromJsonAsync<CartItemCountDto>("/api/payment/shopping/cart/count", JsonOptions);

        count!.Count.Should().Be(0);
    }

    [Fact]
    public async Task Explorer_sees_the_discounted_price_of_a_tour_in_the_cart_on_an_active_discount_and_the_total_to_pay()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var synagogue = ProductSeed.Synagogue;
        var gallery = ProductSeed.CheapGallery;
        var discount = DiscountSeed.SecondExplorerActiveSynagogue;

        var cart = await client.GetFromJsonAsync<CartDto>("/api/payment/shopping/cart", JsonOptions);

        cart!.Items.Should().BeEquivalentTo(new[]
        {
            new CartItemDto(synagogue.EntityId, synagogue.Name, synagogue.Price, discount.Percent, discount.Apply(synagogue.Price)),
            new CartItemDto(gallery.EntityId, gallery.Name, gallery.Price, null, null),
        });
        cart.TotalPrice.Should().Be(discount.Apply(synagogue.Price) + gallery.Price);
    }

    [Fact]
    public async Task Explorer_sees_the_name_and_price_of_a_published_tour_on_offer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedModeratelyPricedFortress;

        var offer = await client.GetFromJsonAsync<TourOfferDto>($"/api/payment/shopping/tours/{tour.Id}", JsonOptions);

        offer.Should().BeEquivalentTo(new TourOfferDto(tour.Id, tour.Name, tour.Price, null, null));
    }

    [Fact]
    public async Task Explorer_sees_the_discounted_price_of_a_tour_on_an_active_discount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedExpensiveMountain;
        var discount = DiscountSeed.SecondExplorerActiveMountain;

        var offer = await client.GetFromJsonAsync<TourOfferDto>($"/api/payment/shopping/tours/{tour.Id}", JsonOptions);

        offer.Should().BeEquivalentTo(new TourOfferDto(tour.Id, tour.Name, tour.Price, discount.Percent, discount.Apply(tour.Price)));
    }

    public static TheoryData<Guid> ToursThatAreNotPublished => new()
    {
        TourSeed.SecondExplorersTrail.Id,
        TourSeed.ArchivedCastle.Id,
        Guid.Parse("7a1c2e9b-0000-4000-8000-000000000404"),
    };

    [Theory]
    [MemberData(nameof(ToursThatAreNotPublished))]
    public async Task A_draft_archived_or_missing_tour_is_not_on_offer(Guid tourId)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/payment/shopping/tours/{tourId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Explorer_sees_only_their_own_gift_cards_that_are_neither_used_nor_expired()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var now = DateTime.UtcNow;
        var expectedGiftCards = GiftCardSeed.All
            .Where(giftCard => giftCard.RecipientId == WellKnownUsers.Explorer && giftCard.CurrentStatus(now) == GiftCardStatus.Valid);

        var giftCards = await client.GetFromJsonAsync<List<UsableGiftCardDto>>("/api/payment/shopping/gift-cards", JsonOptions);

        giftCards!.Select(giftCard => (giftCard.Id, giftCard.Amount)).Should()
            .BeEquivalentTo(expectedGiftCards.Select(giftCard => (giftCard.Id, giftCard.Amount)));
    }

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
    public async Task Anonymous_user_cannot_see_their_usable_gift_cards()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/shopping/gift-cards");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_usable_gift_cards()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/payment/shopping/gift-cards");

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

    [Fact]
    public async Task Anonymous_user_cannot_see_a_cart()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/payment/shopping/cart");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_a_cart()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/payment/shopping/cart");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
