using FluentAssertions;
using Games.Domain.PeakConquests;
using Xunit;

namespace Games.Tests.Unit.PeakConquests;

public class ClubBadgesTests
{
    private static ClubBadges CreateBadges(int easy, int medium, int hard) => new(
    [
        .. Enumerable.Repeat(PeakConquestDifficulty.Easy, easy),
        .. Enumerable.Repeat(PeakConquestDifficulty.Medium, medium),
        .. Enumerable.Repeat(PeakConquestDifficulty.Hard, hard)
    ]);

    [Theory]
    [InlineData(PeakConquestDifficulty.Easy, 0, 0)]
    [InlineData(PeakConquestDifficulty.Medium, 3, 0)]
    [InlineData(PeakConquestDifficulty.Hard, 0, 5)]
    public void Club_with_enough_badges_for_the_difficulty_lacks_none(PeakConquestDifficulty difficulty, int easyBadges, int mediumBadges)
    {
        var badges = CreateBadges(easyBadges, mediumBadges, 0);

        var missing = badges.MissingFor(difficulty);

        missing.Should().BeNull();
    }

    // The club has plenty of badges of the difficulties that do not count.
    [Theory]
    [InlineData(PeakConquestDifficulty.Medium, 2, 9, PeakConquestDifficulty.Easy)]
    [InlineData(PeakConquestDifficulty.Hard, 9, 4, PeakConquestDifficulty.Medium)]
    public void Club_one_badge_short_lacks_one_from_the_difficulty_below(
        PeakConquestDifficulty difficulty, int easyBadges, int mediumBadges, PeakConquestDifficulty missingFrom)
    {
        var badges = CreateBadges(easyBadges, mediumBadges, 9);

        var missing = badges.MissingFor(difficulty);

        missing.Should().Be(new BadgeShortage(1, missingFrom));
    }

    [Fact]
    public void Club_is_allowed_only_the_difficulties_for_which_it_lacks_no_badges()
    {
        var badges = CreateBadges(3, 4, 0);

        var allowed = badges.AllowedDifficulties();

        allowed.Should().BeEquivalentTo([PeakConquestDifficulty.Easy, PeakConquestDifficulty.Medium]);
    }
}
