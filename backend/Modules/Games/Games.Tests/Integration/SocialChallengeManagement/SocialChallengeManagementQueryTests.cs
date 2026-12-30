using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Locations;
using Games.Application.SocialChallengeManagement;
using Games.Domain.TraitorGames;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SocialChallengeManagement;

public class SocialChallengeManagementQueryTests : BaseIntegrationTest
{
    public SocialChallengeManagementQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Social_challenge_details_show_its_window_with_the_computed_end_and_its_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = SocialChallengeSeed.DraftMorningRun;

        var challenge = await client.GetFromJsonAsync<SocialChallengeDto>($"/api/games/challenges/{seeded.Id}", JsonOptions);

        challenge.Should().BeEquivalentTo(
            new SocialChallengeDto(
                seeded.Id,
                seeded.Name,
                seeded.Window.Start,
                seeded.Window.Duration,
                seeded.Window.End(),
                seeded.RequiredParticipants,
                seeded.OffersTraitor,
                seeded.RangeInMeters,
                seeded.Xp,
                seeded.CompletionMessage,
                seeded.Status,
                new LocationDto(seeded.Location!.Latitude, seeded.Location.Longitude)),
            options => options.ComparingRecordsByMembers());
    }

    [Fact]
    public async Task Details_of_a_challenge_that_offers_a_traitor_game_show_that_it_offers_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var challenge = await client.GetFromJsonAsync<SocialChallengeDto>($"/api/games/challenges/{SocialChallengeSeed.PublishedFortressGatheringOffersTraitor.Id}", JsonOptions);

        challenge!.OffersTraitor.Should().BeTrue();
    }

    [Fact]
    public async Task Social_challenge_without_a_location_has_no_location_in_its_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var challenge = await client.GetFromJsonAsync<SocialChallengeDto>($"/api/games/challenges/{SocialChallengeSeed.DraftSquareMeetup.Id}", JsonOptions);

        challenge!.Location.Should().BeNull();
    }

    [Fact]
    public async Task Details_of_an_unknown_social_challenge_are_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/challenges/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Neighborhood_of_a_place_shows_its_published_quizzes_and_not_a_draft_at_the_same_place()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var neighborhood = await client.GetFromJsonAsync<TraitorNeighborhoodDto>(
            "/api/games/challenges/traitor-neighborhood?latitude=45.2551&longitude=19.8451", JsonOptions);

        neighborhood!.RadiusInMeters.Should().Be(TraitorGameSettings.Default.NeighborhoodRadiusInMeters);
        neighborhood.RequiredQuizCount.Should().Be(TraitorGame.MinimumPoints);
        var seeded = QuizSeed.PublishedFreedomSquare;
        neighborhood.Quizzes.Should().ContainEquivalentOf(
            new TraitorNeighborhoodQuizDto(
                seeded.Id,
                seeded.Name,
                new LocationDto(seeded.Location!.Location.Latitude, seeded.Location.Location.Longitude)),
            options => options.ComparingRecordsByMembers());
        neighborhood.Quizzes.Select(quiz => quiz.Id).Should().NotContain(QuizSeed.DraftCityHall.Id);
    }

    [Fact]
    public async Task Neighborhood_of_an_invalid_place_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/games/challenges/traitor-neighborhood?latitude=91&longitude=19.8451");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_neighborhood()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/challenges/traitor-neighborhood?latitude=45.2551&longitude=19.8451");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_see_a_neighborhood()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/games/challenges/traitor-neighborhood?latitude=45.2551&longitude=19.8451");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
