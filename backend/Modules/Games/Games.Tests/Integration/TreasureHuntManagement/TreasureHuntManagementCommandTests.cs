using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.HiddenPoints;
using Games.Application.Locations;
using Games.Application.Questions;
using Games.Application.QuizLocations;
using Games.Application.TreasureHuntManagement;
using Games.Domain.TreasureHunts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntManagement;

public class TreasureHuntManagementCommandTests : BaseIntegrationTest
{
    public TreasureHuntManagementCommandTests(GamesApiFactory factory) : base(factory) { }

    private static HuntQuizDto QuizRequest() => new(
        "Katedrala",
        "Stanite ispred katedrale i odgovorite na pitanje.",
        [new QuestionDto("Koliko je visok toranj?", [new AnswerOptionDto("72 metra", true), new AnswerOptionDto("30 metara", false)])],
        new QuizLocationDto(45.2553, 19.8448, 60));

    private static CreateTreasureHuntDto CreateRequest() => new(
        "Tragovima centra",
        "Od katedrale do Dunavskog parka.",
        120,
        QuizRequest(),
        [
            new HuntLocationChallengeDto("Prvi trag", new LocationDto(45.2560, 19.8460), [new HiddenPointDto("/uploads/prvi.jpg", new LocationDto(45.2569, 19.8460))]),
            new HuntLocationChallengeDto("Drugi trag", new LocationDto(45.2540, 19.8480), [new HiddenPointDto("/uploads/drugi.jpg", new LocationDto(45.2531, 19.8480))]),
            new HuntLocationChallengeDto("Treći trag", new LocationDto(45.2546, 19.8510), [new HiddenPointDto("/uploads/treci.jpg", new LocationDto(45.2546, 19.8523))])
        ]);

    private static UpdateTreasureHuntDto UpdateRequest() => new(
        "Kratka potraga",
        "Samo dva traga posle kviza.",
        80,
        QuizRequest(),
        [
            new HuntLocationChallengeDto("Novi prvi trag", new LocationDto(45.2570, 19.8470), [new HiddenPointDto("/uploads/novi-prvi.jpg", new LocationDto(45.2579, 19.8470))]),
            new HuntLocationChallengeDto("Novi drugi trag", new LocationDto(45.2530, 19.8490), [new HiddenPointDto("/uploads/novi-drugi.jpg", new LocationDto(45.2521, 19.8490))])
        ]);

    private static List<HuntLocationChallengeDto> ToDtos(IEnumerable<HuntLocationChallenge> challenges) =>
        challenges
            .Select(challenge => new HuntLocationChallengeDto(
                challenge.Name,
                new LocationDto(challenge.Layout.StartLocation.Latitude, challenge.Layout.StartLocation.Longitude),
                challenge.Layout.HiddenPoints
                    .Select(point => new HiddenPointDto(point.ImageUrl, new LocationDto(point.Location.Latitude, point.Location.Longitude)))
                    .ToList()))
            .ToList();

    [Fact]
    public async Task Administrator_creates_a_draft_treasure_hunt_with_its_challenges_in_the_order_they_were_sent()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = CreateRequest();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.PostAsJsonAsync("/api/games/treasure-hunts", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore + 1);
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == createdId);
        stored.Status.Should().Be(TreasureHuntStatus.Draft);
        stored.Name.Should().Be(request.Name);
        stored.Description.Should().Be(request.Description);
        stored.Xp.Should().Be(request.Xp);
        stored.Quiz.Name.Should().Be(request.Quiz.Name);
        stored.Quiz.Location.RangeInMeters.Should().Be(request.Quiz.Location.RangeInMeters);
        ToDtos(stored.LocationChallenges).Should().BeEquivalentTo(request.LocationChallenges, options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }

    [Fact]
    public async Task Treasure_hunt_with_one_location_challenge_is_rejected_and_no_treasure_hunt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = CreateRequest() with { LocationChallenges = [CreateRequest().LocationChallenges[0]] };
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.PostAsJsonAsync("/api/games/treasure-hunts", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/games/treasure-hunts", CreateRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_create_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync("/api/games/treasure-hunts", CreateRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_changes_a_draft_treasure_hunt_to_fewer_challenges_and_only_the_new_challenges_are_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = UpdateRequest();
        var seeded = TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges;

        var response = await client.PutAsJsonAsync($"/api/games/treasure-hunts/{seeded.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == seeded.Id);
        stored.Name.Should().Be(request.Name);
        stored.Description.Should().Be(request.Description);
        stored.Xp.Should().Be(request.Xp);
        stored.Status.Should().Be(TreasureHuntStatus.Draft);
        stored.Quiz.Name.Should().Be(request.Quiz.Name);
        ToDtos(stored.LocationChallenges).Should().BeEquivalentTo(request.LocationChallenges, options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }

    [Fact]
    public async Task Changing_a_published_treasure_hunt_is_rejected_and_its_stored_content_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = TreasureHuntSeed.PublishedFortress;

        var response = await client.PutAsJsonAsync($"/api/games/treasure-hunts/{seeded.Id}", UpdateRequest());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHunts.Single(treasureHunt => treasureHunt.Id == seeded.Id);
        stored.Name.Should().Be(seeded.Name);
        stored.Description.Should().Be(seeded.Description);
        stored.Xp.Should().Be(seeded.Xp);
        stored.Status.Should().Be(TreasureHuntStatus.Published);
        stored.Quiz.Name.Should().Be(seeded.Quiz.Name);
        ToDtos(stored.LocationChallenges).Should().BeEquivalentTo(ToDtos(seeded.LocationChallenges), options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }

    [Fact]
    public async Task Changing_an_unknown_treasure_hunt_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.PutAsJsonAsync($"/api/games/treasure-hunts/{unknownId}", UpdateRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
        assertContext.TreasureHunts.Should().NotContain(treasureHunt => treasureHunt.Id == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}", UpdateRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_change_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}", UpdateRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_deletes_a_draft_treasure_hunt_and_it_is_gone_with_its_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seededId = TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.DeleteAsync($"/api/games/treasure-hunts/{seededId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore - 1);
        assertContext.TreasureHunts.Should().NotContain(treasureHunt => treasureHunt.Id == seededId);
    }

    [Fact]
    public async Task Administrator_deletes_an_archived_treasure_hunt_and_the_badges_awarded_for_it_stay_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seededId = TreasureHuntSeed.ArchivedLimanPark.Id;
        var awardedBadgeIds = TreasureHuntBadgeSeed.All.Where(badge => badge.TreasureHuntId == seededId).Select(badge => badge.Id);

        var response = await client.DeleteAsync($"/api/games/treasure-hunts/{seededId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Should().NotContain(treasureHunt => treasureHunt.Id == seededId);
        assertContext.TreasureHuntBadges.Where(badge => badge.TreasureHuntId == seededId).Select(badge => badge.Id)
            .Should().BeEquivalentTo(awardedBadgeIds);
    }

    [Fact]
    public async Task Deleting_a_published_treasure_hunt_is_rejected_and_the_treasure_hunt_stays_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seededId = TreasureHuntSeed.PublishedFortress.Id;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.DeleteAsync($"/api/games/treasure-hunts/{seededId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
        assertContext.TreasureHunts.Should().Contain(treasureHunt => treasureHunt.Id == seededId);
    }

    [Fact]
    public async Task Deleting_an_unknown_treasure_hunt_is_rejected_and_nothing_is_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHunts.Count();

        var response = await client.DeleteAsync($"/api/games/treasure-hunts/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHunts.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
