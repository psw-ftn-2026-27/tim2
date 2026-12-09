using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntBadges;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntBadges;

public class TreasureHuntBadgesQueryTests : BaseIntegrationTest
{
    public TreasureHuntBadgesQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Player_sees_only_their_own_badges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expectedTreasureHuntIds = TreasureHuntBadgeSeed.All
            .Where(badge => badge.PlayerId == WellKnownUsers.Explorer)
            .Select(badge => badge.TreasureHuntId);

        var badges = await client.GetFromJsonAsync<List<TreasureHuntBadgeDto>>("/api/games/treasure-hunt-badges", JsonOptions);

        badges!.Select(badge => badge.TreasureHuntId).Should().BeEquivalentTo(expectedTreasureHuntIds);
    }

    [Fact]
    public async Task Player_sees_their_badges_from_the_newest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var badges = await client.GetFromJsonAsync<List<TreasureHuntBadgeDto>>("/api/games/treasure-hunt-badges", JsonOptions);

        badges!.Select(badge => badge.AwardedAt).Should().BeInDescendingOrder();
    }

    [Fact]
    public async Task Badge_of_an_existing_treasure_hunt_has_a_link_and_badge_of_a_deleted_one_stays_without_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var badges = await client.GetFromJsonAsync<List<TreasureHuntBadgeDto>>("/api/games/treasure-hunt-badges", JsonOptions);

        badges!.Single(badge => badge.TreasureHuntId == TreasureHuntBadgeSeed.ExplorersGoldLimanPark.TreasureHuntId)
            .TreasureHuntExists.Should().BeTrue();
        var deletedHuntBadge = badges!.Single(badge => badge.TreasureHuntId == TreasureHuntBadgeSeed.ExplorersBronzeDeletedTreasureHunt.TreasureHuntId);
        deletedHuntBadge.TreasureHuntExists.Should().BeFalse();
        deletedHuntBadge.TreasureHuntName.Should().Be(TreasureHuntBadgeSeed.ExplorersBronzeDeletedTreasureHunt.TreasureHuntName);
        deletedHuntBadge.Place.Should().Be(3);
    }
}
