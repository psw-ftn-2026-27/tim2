using System.Net;
using FluentAssertions;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntLifecycle;

public class TreasureHuntLifecycleCommandTests : BaseIntegrationTest
{
    public TreasureHuntLifecycleCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_publishes_a_draft_treasure_hunt_and_it_is_stored_as_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Published);
    }

    [Fact]
    public async Task Publishing_an_already_published_treasure_hunt_is_rejected_and_its_stored_state_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedFortress.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.PublishedFortress.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Published);
    }

    [Fact]
    public async Task Publishing_an_unknown_treasure_hunt_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{unknownId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
        assertContext.TreasureHunts.Should().NotContain(treasureHunt => treasureHunt.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_publish_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_retires_a_published_treasure_hunt_and_it_is_stored_as_retired()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedFortress.Id}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.PublishedFortress.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Retired);
    }

    [Fact]
    public async Task Retiring_a_draft_treasure_hunt_is_rejected_and_its_stored_state_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Draft);
    }

    [Fact]
    public async Task Retiring_an_unknown_treasure_hunt_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{unknownId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
        assertContext.TreasureHunts.Should().NotContain(treasureHunt => treasureHunt.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_retire_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedFortress.Id}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_retire_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedFortress.Id}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_archives_a_retired_treasure_hunt_and_its_three_fastest_players_get_badges_for_their_places()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredQuay.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.RetiredQuay.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Archived);
        var badges = assertContext.TreasureHuntBadges
            .Where(badge => badge.TreasureHuntId == TreasureHuntSeed.RetiredQuay.Id)
            .AsEnumerable()
            .Select(badge => (badge.PlayerId, badge.Place.Value));
        badges.Should().BeEquivalentTo(
        [
            (TreasureHuntAttemptSeed.SecondExplorersQuayCompletedInHalfAnHour.PlayerId, 1),
            (TreasureHuntAttemptSeed.UnknownPlayersQuayCompletedInFortyFiveMinutes.PlayerId, 2),
            (TreasureHuntAttemptSeed.ExplorersQuayCompletedInAnHour.PlayerId, 3)
        ]);
    }

    [Fact]
    public async Task Archiving_a_published_treasure_hunt_is_rejected_and_its_stored_state_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedFortress.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.PublishedFortress.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Published);
    }

    [Fact]
    public async Task Archiving_a_treasure_hunt_with_an_attempt_in_progress_is_rejected_and_it_stays_retired_without_badges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredCityPark.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == TreasureHuntSeed.RetiredCityPark.Id);
        stored.Status.Should().Be(TreasureHuntStatus.Retired);
        assertContext.TreasureHuntBadges.Should().NotContain(badge => badge.TreasureHuntId == TreasureHuntSeed.RetiredCityPark.Id);
    }

    [Fact]
    public async Task Archiving_an_unknown_treasure_hunt_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{unknownId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
        assertContext.TreasureHunts.Should().NotContain(treasureHunt => treasureHunt.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_archive_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredQuay.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_archive_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredQuay.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
