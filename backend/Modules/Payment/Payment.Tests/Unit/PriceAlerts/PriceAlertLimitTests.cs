using FluentAssertions;
using Payment.Domain.PriceAlerts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PriceAlerts;

public class PriceAlertLimitTests
{
    [Fact]
    public void Tenth_alert_of_a_user_is_allowed()
    {
        var ensure = () => new PriceAlertLimit().EnsureRoomForAnother(9);

        ensure.Should().NotThrow();
    }

    [Fact]
    public void Eleventh_alert_of_a_user_is_rejected()
    {
        var ensure = () => new PriceAlertLimit().EnsureRoomForAnother(10);

        ensure.Should().Throw<DomainException>();
    }
}
