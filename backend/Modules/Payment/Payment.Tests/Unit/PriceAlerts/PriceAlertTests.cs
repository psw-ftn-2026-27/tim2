using FluentAssertions;
using Payment.Domain.PriceAlerts;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.PriceAlerts;

public class PriceAlertTests
{
    private const int CurrentPrice = 500;

    [Theory]
    [InlineData(1)]
    [InlineData(CurrentPrice - 1)]
    public void Target_price_can_be_anything_from_one_to_just_below_the_current_price(int targetPrice)
    {
        var alert = CreateAlert(targetPrice);

        alert.TargetPrice.Should().Be(targetPrice);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(CurrentPrice)]
    [InlineData(CurrentPrice + 1)]
    public void Target_price_that_is_not_positive_or_not_below_the_current_price_is_rejected(int targetPrice)
    {
        var create = () => CreateAlert(targetPrice);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_the_target_price_compares_it_with_the_price_at_that_moment()
    {
        var alert = CreateAlert(400);

        var change = () => alert.ChangeTargetPrice(350, 300);

        change.Should().Throw<DomainException>();
        alert.TargetPrice.Should().Be(400);
    }

    private static PriceAlert CreateAlert(int targetPrice)
    {
        return new PriceAlert(WellKnownUsers.Explorer, Guid.NewGuid(), "Obilazak galerija", targetPrice, CurrentPrice);
    }
}
