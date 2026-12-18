using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.HiddenPoints;
using Games.Application.Locations;
using Games.Application.Questions;
using Games.Application.QuizLocations;
using Games.Application.TreasureHuntManagement;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntManagement;

public class TreasureHuntManagementQueryTests : BaseIntegrationTest
{
    public TreasureHuntManagementQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Treasure_hunt_details_show_its_quiz_and_its_location_challenges_by_their_ordinal_numbers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges;

        var treasureHunt = await client.GetFromJsonAsync<TreasureHuntDto>($"/api/games/treasure-hunts/{seeded.Id}", JsonOptions);

        treasureHunt.Should().BeEquivalentTo(
            new TreasureHuntDto(
                seeded.Id,
                seeded.Name,
                seeded.Description,
                seeded.Xp,
                seeded.Status,
                new HuntQuizDto(
                    seeded.Quiz.Name,
                    seeded.Quiz.Instructions,
                    seeded.Quiz.Questions.Items
                        .Select(question => new QuestionDto(
                            question.Text,
                            question.Options.Select(option => new AnswerOptionDto(option.Text, option.IsCorrect)).ToList()))
                        .ToList(),
                    new QuizLocationDto(seeded.Quiz.Location.Location.Latitude, seeded.Quiz.Location.Location.Longitude, seeded.Quiz.Location.RangeInMeters)),
                seeded.LocationChallenges
                    .Select(challenge => new HuntLocationChallengeDto(
                        challenge.Name,
                        new LocationDto(challenge.Layout.StartLocation.Latitude, challenge.Layout.StartLocation.Longitude),
                        challenge.Layout.HiddenPoints
                            .Select(point => new HiddenPointDto(point.ImageUrl, new LocationDto(point.Location.Latitude, point.Location.Longitude)))
                            .ToList()))
                    .ToList()),
            options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }

    [Fact]
    public async Task Treasure_hunt_list_shows_the_seeded_treasure_hunts_each_counting_its_quiz_and_its_location_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var treasureHunts = await client.GetFromJsonAsync<PageResult<TreasureHuntSummaryDto>>("/api/games/treasure-hunts?pageSize=100", JsonOptions);

        treasureHunts!.TotalCount.Should().Be(TreasureHuntSeed.All.Length);
        treasureHunts.Items.Should().BeEquivalentTo(TreasureHuntSeed.All.Select(seeded => new TreasureHuntSummaryDto(
            seeded.Id,
            seeded.Name,
            seeded.Status,
            1 + seeded.LocationChallenges.Count)));
    }
}
