using FluentAssertions;
using Payment.Domain.GiftCards;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.GiftCards;

public class GiftCardTests
{
    [Fact]
    public void Gift_card_cannot_be_created_for_the_sender_themselves()
    {
        var create = () => new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.Explorer, 50, "Poruka", DateTime.UtcNow);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(9)]
    [InlineData(0)]
    [InlineData(1001)]
    public void Gift_card_with_an_amount_outside_10_to_1000_is_rejected(int amount)
    {
        var create = () => new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, amount, "Poruka", DateTime.UtcNow);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(10)]
    [InlineData(1000)]
    public void Gift_card_with_an_amount_on_the_edge_of_the_range_is_created(int amount)
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, amount, "Poruka", DateTime.UtcNow);

        giftCard.Amount.Should().Be(amount);
    }

    [Fact]
    public void Gift_card_with_a_message_longer_than_200_characters_is_rejected()
    {
        var create = () => new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, new string('a', 201), DateTime.UtcNow);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(30)]
    [InlineData(1)]
    public void Recipient_is_told_that_the_gift_card_expires_in_its_last_thirty_days(int daysBeforeExpiry)
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);
        var now = giftCard.ExpiresAt.AddDays(-daysBeforeExpiry);

        giftCard.MarkExpiryNoticeSent(now);

        giftCard.ExpiryNoticeSentAt.Should().Be(now);
    }

    [Theory]
    [InlineData(31)]
    [InlineData(-1)]
    public void Recipient_is_not_told_earlier_than_thirty_days_before_or_after_the_expiry(int daysBeforeExpiry)
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);

        var mark = () => giftCard.MarkExpiryNoticeSent(giftCard.ExpiresAt.AddDays(-daysBeforeExpiry));

        mark.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recipient_of_a_used_gift_card_is_not_told_that_it_expires()
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);
        giftCard.Use(WellKnownUsers.SecondExplorer, DateTime.UtcNow);

        var mark = () => giftCard.MarkExpiryNoticeSent(giftCard.ExpiresAt.AddDays(-1));

        mark.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recipient_is_told_that_the_gift_card_expires_only_once()
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);
        giftCard.MarkExpiryNoticeSent(giftCard.ExpiresAt.AddDays(-20));

        var mark = () => giftCard.MarkExpiryNoticeSent(giftCard.ExpiresAt.AddDays(-19));

        mark.Should().Throw<DomainException>();
    }

    [Fact]
    public void Gift_card_expires_three_years_after_creation()
    {
        var createdAt = new DateTime(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc);

        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", createdAt);

        giftCard.ExpiresAt.Should().Be(createdAt.AddYears(3));
    }

    [Fact]
    public void Gift_card_is_valid_until_its_expiry_and_expired_after_it()
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);

        var beforeExpiry = giftCard.CurrentStatus(giftCard.ExpiresAt.AddDays(-1));
        var afterExpiry = giftCard.CurrentStatus(giftCard.ExpiresAt.AddDays(1));

        beforeExpiry.Should().Be(GiftCardStatus.Valid);
        afterExpiry.Should().Be(GiftCardStatus.Expired);
    }

    [Fact]
    public void Gift_card_sent_to_someone_else_cannot_be_used()
    {
        var giftCard = CreateGiftCardForSecondExplorer();

        var use = () => giftCard.Use(WellKnownUsers.ThirdExplorer, DateTime.UtcNow);

        use.Should().Throw<DomainException>();
    }

    [Fact]
    public void Gift_card_that_is_already_used_cannot_be_used_again()
    {
        var giftCard = CreateGiftCardForSecondExplorer();
        giftCard.Use(WellKnownUsers.SecondExplorer, DateTime.UtcNow);

        var use = () => giftCard.Use(WellKnownUsers.SecondExplorer, DateTime.UtcNow);

        use.Should().Throw<DomainException>();
    }

    [Fact]
    public void Expired_gift_card_cannot_be_used()
    {
        var giftCard = CreateGiftCardForSecondExplorer();

        var use = () => giftCard.Use(WellKnownUsers.SecondExplorer, giftCard.ExpiresAt.AddDays(1));

        use.Should().Throw<DomainException>();
    }

    [Fact]
    public void Gift_card_is_used_after_its_recipient_uses_it()
    {
        var giftCard = CreateGiftCardForSecondExplorer();
        var now = DateTime.UtcNow;

        giftCard.Use(WellKnownUsers.SecondExplorer, now);

        giftCard.CurrentStatus(now).Should().Be(GiftCardStatus.Used);
    }

    [Theory]
    [InlineData(120, 50)]
    [InlineData(50, 50)]
    [InlineData(30, 30)]
    [InlineData(0, 0)]
    public void Gift_card_discount_is_the_smaller_of_its_amount_and_the_price_so_the_price_never_goes_below_zero(int totalPrice, int expectedDiscount)
    {
        var giftCard = CreateGiftCardForSecondExplorer();

        var discount = giftCard.DiscountOn(totalPrice);

        discount.Should().Be(expectedDiscount);
    }

    [Theory]
    [InlineData(120, 0)]
    [InlineData(50, 0)]
    [InlineData(30, 20)]
    [InlineData(0, 50)]
    public void Part_of_the_gift_card_above_the_price_is_forfeited(int totalPrice, int expectedForfeited)
    {
        var giftCard = CreateGiftCardForSecondExplorer();

        var forfeited = giftCard.ForfeitedOn(totalPrice);

        forfeited.Should().Be(expectedForfeited);
    }

    private static GiftCard CreateGiftCardForSecondExplorer()
    {
        return new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);
    }
}
