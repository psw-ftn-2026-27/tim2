using FluentAssertions;
using Games.Domain.TreasureHuntBadges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntBadges;

public class TreasureHuntBadgeTests
{
    private static readonly DateTime AwardedAt = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Badge_cannot_be_awarded_without_the_name_of_its_treasure_hunt(string treasureHuntName)
    {
        var awarding = () => new TreasureHuntBadge(Guid.NewGuid(), Guid.NewGuid(), treasureHuntName, new BadgePlace(1), AwardedAt);

        awarding.Should().Throw<DomainException>();
    }

    [Fact]
    public void Badge_for_the_second_place_is_named_silver_seeker_of_its_treasure_hunt()
    {
        var badge = new TreasureHuntBadge(Guid.NewGuid(), Guid.NewGuid(), "Blago Starog grada", new BadgePlace(2), AwardedAt);

        badge.Name.Should().Be("Silver Seeker – Blago Starog grada");
    }
}
