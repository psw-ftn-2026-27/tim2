using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorGameStatisticsViewing;
using Games.Domain.TraitorGames;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGameStatisticsViewing;

public class TraitorGameStatisticsViewingQueryTests : BaseIntegrationTest
{
    // The database may return the games in another order, and a sum of doubles depends on the order.
    private const double Precision = 1e-9;

    public TraitorGameStatisticsViewingQueryTests(GamesApiFactory factory) : base(factory) { }

    // The expectation comes from the calculator over every seeded game, so it still holds when the seed grows, and it
    // fails when the players, tasks or votes are not loaded.
    [Fact]
    public async Task Administrator_gets_the_statistics_the_domain_calculates_over_all_seeded_games()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var expected = new TraitorGameStatisticsCalculator().Calculate(TraitorGameSeed.All.ToList());

        var overview = await client.GetFromJsonAsync<TraitorStatisticsOverviewDto>("/api/games/traitor-games/statistics", JsonOptions);

        var statistics = overview!.AllChallenges;
        statistics.TraitorWinRate.Should().BeApproximately(expected.TraitorWinRate, Precision);
        statistics.TraitorFoundRate.Should().BeApproximately(expected.TraitorFoundRate, Precision);
        statistics.AverageSolvedTeamTaskRate.Should().BeApproximately(expected.AverageSolvedTeamTaskRate, Precision);
        statistics.AverageTraitorVoteRate.Should().BeApproximately(expected.AverageTraitorVoteRate, Precision);
        statistics.AveragePlayerCount.Should().BeApproximately(expected.AveragePlayerCount, Precision);
        statistics.TraitorAloneInRangeLockRate.Should().BeApproximately(expected.TraitorAloneInRangeLockRate, Precision);
        statistics.CancelledGameRate.Should().BeApproximately(expected.CancelledGameRate, Precision);
    }

    // No game is seeded on the fortress challenge. The only cancelled game is on the riverbank challenge, which does not
    // offer a Traitor game, so it shows only in the values of all challenges.
    [Fact]
    public async Task Every_challenge_that_offers_a_traitor_game_has_a_row_and_the_total_also_covers_games_of_the_others()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var expectedNames = SocialChallengeSeed.All.Where(challenge => challenge.OffersTraitor).ToDictionary(challenge => challenge.Id, challenge => challenge.Name);

        var overview = await client.GetFromJsonAsync<TraitorStatisticsOverviewDto>("/api/games/traitor-games/statistics", JsonOptions);

        overview!.Challenges.ToDictionary(row => row.ChallengeId, row => row.ChallengeName).Should().BeEquivalentTo(expectedNames);
        overview.Challenges.Single(row => row.ChallengeId == SocialChallengeSeed.PublishedFortressGatheringOffersTraitor.Id).Statistics
            .Should().Be(new TraitorGameStatisticsDto(null, null, null, null, null, null, null));
        overview.Challenges.Single(row => row.ChallengeId == SocialChallengeSeed.PublishedSynagogueEveningOffersTraitor.Id).Statistics
            .CancelledGameRate.Should().Be(0);
        overview.AllChallenges.CancelledGameRate.Should().BePositive();
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_traitor_game_statistics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/traitor-games/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_see_the_traitor_game_statistics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync("/api/games/traitor-games/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
