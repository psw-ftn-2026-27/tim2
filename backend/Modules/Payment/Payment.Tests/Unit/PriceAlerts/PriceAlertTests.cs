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

    [Fact]
    public void Alert_is_triggered_once_the_price_is_below_the_target()
    {
        var alert = CreateAlert(400);
        var now = DateTime.UtcNow;

        alert.Trigger(399, now);

        alert.TriggeredAt.Should().Be(now);
    }

    [Fact]
    public void Alert_is_not_triggered_by_a_price_equal_to_the_target()
    {
        var alert = CreateAlert(400);

        var trigger = () => alert.Trigger(400, DateTime.UtcNow);

        trigger.Should().Throw<DomainException>();
        alert.TriggeredAt.Should().BeNull();
    }

    [Fact]
    public void Alert_cannot_be_triggered_twice()
    {
        var alert = CreateAlert(400);
        alert.Trigger(300, DateTime.UtcNow);

        var trigger = () => alert.Trigger(300, DateTime.UtcNow);

        trigger.Should().Throw<DomainException>();
    }

    [Fact]
    public void Target_price_of_a_triggered_alert_cannot_be_changed()
    {
        var alert = CreateAlert(400);
        alert.Trigger(300, DateTime.UtcNow);

        var change = () => alert.ChangeTargetPrice(200, 300);

        change.Should().Throw<DomainException>();
        alert.TargetPrice.Should().Be(400);
    }

    private static PriceAlert CreateAlert(int targetPrice)
    {
        return new PriceAlert(WellKnownUsers.Explorer, Guid.NewGuid(), "Obilazak galerija", targetPrice, CurrentPrice);
    }
}
