using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorGameVoting;
using Games.Domain.TraitorGames;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGameVoting;

public class TraitorGameVotingQueryTests : BaseIntegrationTest
{
    public TraitorGameVotingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Reveal_of_a_finished_game_holds_the_winner_the_traitor_the_progress_of_the_team_and_all_votes()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameFinishedWithTeamWinning;

        var reveal = await client.GetFromJsonAsync<TraitorRevealDto>($"/api/games/traitor-games/{seeded.Id}/reveal", JsonOptions);

        reveal!.Winner.Should().Be(TraitorGameWinner.Team);
        reveal.TraitorId.Should().Be(WellKnownUsers.SeventhExplorer);
        reveal.IsTraitorFound.Should().BeTrue();
        reveal.SolvedTeamTaskCount.Should().Be(3);
        reveal.TeamTaskCount.Should().Be(6);
        reveal.Votes.Should().BeEquivalentTo([
            new TraitorRevealedVoteDto(WellKnownUsers.SecondExplorer, WellKnownUsers.SeventhExplorer),
            new TraitorRevealedVoteDto(WellKnownUsers.SixthExplorer, null),
            new TraitorRevealedVoteDto(WellKnownUsers.SeventhExplorer, WellKnownUsers.SecondExplorer),
            new TraitorRevealedVoteDto(WellKnownUsers.EighthExplorer, WellKnownUsers.SeventhExplorer)
        ]);
    }

    [Fact]
    public async Task Reveal_during_the_voting_is_rejected_and_does_not_give_the_traitor_away()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer;

        var response = await client.GetAsync($"/api/games/traitor-games/{seeded.Id}/reveal");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain(seeded.TraitorId!.Value.ToString());
    }

    // ThirdExplorer got the offer of this game and declined it.
    [Fact]
    public async Task Reveal_is_refused_to_a_player_who_is_not_in_the_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningGameFinishedWithTeamWinning.Id}/reveal");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // SeventhExplorer, the traitor, was alone at the lock of PublishedFreedomSquare and with SecondExplorer at the lock
    // of PublishedNameOfMaryChurch. Only for the first one it was recorded who was in range at its start.
    [Fact]
    public async Task Reveal_holds_the_started_locks_with_the_name_of_the_point_and_the_players_in_range()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameFinishedWithTeamWinning;

        var reveal = await client.GetFromJsonAsync<TraitorRevealDto>($"/api/games/traitor-games/{seeded.Id}/reveal", JsonOptions);

        reveal!.Locks.Select(pointLock => pointLock.PointName)
            .Should().BeEquivalentTo([QuizSeed.PublishedFreedomSquare.Name, QuizSeed.PublishedNameOfMaryChurch.Name]);
        reveal.Locks.Single(pointLock => pointLock.PointName == QuizSeed.PublishedFreedomSquare.Name).PlayersInRangeIds
            .Should().BeEquivalentTo([WellKnownUsers.SeventhExplorer]);
        reveal.Locks.Single(pointLock => pointLock.PointName == QuizSeed.PublishedNameOfMaryChurch.Name).PlayersInRangeIds
            .Should().BeEquivalentTo([WellKnownUsers.SeventhExplorer, WellKnownUsers.SecondExplorer]);
        reveal.Locks.Single(pointLock => pointLock.PointName == QuizSeed.PublishedFreedomSquare.Name).PlayersInRangeAtStartIds
            .Should().Equal(WellKnownUsers.EighthExplorer);
        reveal.Locks.Single(pointLock => pointLock.PointName == QuizSeed.PublishedNameOfMaryChurch.Name).PlayersInRangeAtStartIds
            .Should().BeNull();
    }
}
