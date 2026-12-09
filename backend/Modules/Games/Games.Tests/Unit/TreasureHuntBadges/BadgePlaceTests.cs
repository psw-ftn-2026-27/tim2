using FluentAssertions;
using Games.Domain.TreasureHuntBadges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntBadges;

public class BadgePlaceTests
{
    [Theory]
    [InlineData(1, "Gold Seeker", "gold")]
    [InlineData(2, "Silver Seeker", "silver")]
    [InlineData(3, "Bronze Seeker", "bronze")]
    public void Each_badge_place_gives_its_own_name_prefix_and_image(int value, string expectedPrefix, string expectedImageKey)
    {
        var place = new BadgePlace(value);

        place.NamePrefix().Should().Be(expectedPrefix);
        place.ImageKey().Should().Be(expectedImageKey);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Badge_place_outside_the_first_three_is_rejected(int value)
    {
        var creating = () => new BadgePlace(value);

        creating.Should().Throw<DomainException>();
    }
}
