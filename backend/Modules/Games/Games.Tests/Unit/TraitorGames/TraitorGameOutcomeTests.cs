using FluentAssertions;
using Games.Domain.TraitorGames;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorGameOutcomeTests
{
    private const int Traitor = 0;
    private const int Abstained = -1;
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly IReadOnlyList<Guid> Players = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();

    // Four players, so the team of three has six tasks. votes[i] is the place of the player whom player i votes for.
    private static TraitorGame CreateFinishedGame(int[] votes, int solvedTeamTasks, bool traitorSolves = false)
    {
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), Players, TraitorGameSettings.Default, Now);
        foreach (var player in Players)
        {
            game.Accept(player, Now.AddSeconds(10));
        }
        var points = Players.Select(_ => new TraitorTaskPoint(Guid.NewGuid(), [0])).ToList();
        game.Start(Players, Players[Traitor], points, Now.AddSeconds(20));

        var teamTasks = game.Players.Where(player => player.PlayerId != Players[Traitor])
            .SelectMany(player => player.Tasks.Select(task => (player.PlayerId, task.QuizId)))
            .ToList();
        for (var index = 0; index < teamTasks.Count; index++)
        {
            game.AnswerTask(teamTasks[index].PlayerId, teamTasks[index].QuizId, new TraitorTaskAnswer(0, index < solvedTeamTasks), Now.AddMinutes(1));
        }
        if (traitorSolves)
        {
            foreach (var task in game.Players.Single(player => player.PlayerId == Players[Traitor]).Tasks)
            {
                game.AnswerTask(Players[Traitor], task.QuizId, new TraitorTaskAnswer(0, true), Now.AddMinutes(1));
            }
        }

        game.StartVotingIfDue(game.TasksEndAt!.Value);
        var votedAt = game.VotingEndsAt()!.Value.AddSeconds(-1);
        for (var voter = 0; voter < votes.Length; voter++)
        {
            if (votes[voter] != Abstained)
            {
                game.CastVote(Players[voter], Players[votes[voter]], votedAt);
            }
        }
        game.FinishVotingIfDue(game.VotingEndsAt()!.Value);
        return game;
    }

    // The traitor is at place 0, so the votes read as traitor : others in the comments.
    [Theory]
    [InlineData(new[] { 1, 0, 0, 2 }, true)] // 2 : 1 : 1
    [InlineData(new[] { 1, 0, 1, 0 }, false)] // 2 : 2
    [InlineData(new[] { 1, 2, 1, 0 }, false)] // 1 : 2 : 1
    [InlineData(new[] { Abstained, 0, Abstained, Abstained }, true)] // 1 : 0, the others abstained
    [InlineData(new[] { Abstained, Abstained, Abstained, Abstained }, false)]
    public void Traitor_is_found_only_with_strictly_more_votes_than_every_other_player(int[] votes, bool expected)
    {
        var game = CreateFinishedGame(votes, 0);

        var isFound = game.Outcome()!.IsTraitorFound();

        isFound.Should().Be(expected);
    }

    [Theory]
    [InlineData(3, false, true)]
    [InlineData(2, false, false)]
    [InlineData(2, true, false)]
    public void Team_has_solved_enough_with_half_of_its_tasks_and_the_traitors_answers_do_not_count(int solvedTeamTasks, bool traitorSolves, bool expected)
    {
        var game = CreateFinishedGame([1, 0, 0, 0], solvedTeamTasks, traitorSolves);

        var hasSolvedEnough = game.Outcome()!.HasTeamSolvedEnough();

        hasSolvedEnough.Should().Be(expected);
    }

    [Theory]
    [InlineData(true, 3, TraitorGameWinner.Team)]
    [InlineData(true, 2, TraitorGameWinner.Traitor)]
    [InlineData(false, 3, TraitorGameWinner.Traitor)]
    [InlineData(false, 2, TraitorGameWinner.Traitor)]
    public void Team_wins_only_when_the_traitor_is_found_and_it_has_solved_enough(bool traitorIsFound, int solvedTeamTasks, TraitorGameWinner expected)
    {
        int[] votes = traitorIsFound ? [1, 0, 0, 0] : [1, 2, 1, 1];
        var game = CreateFinishedGame(votes, solvedTeamTasks);

        var winner = game.Outcome()!.Winner();

        winner.Should().Be(expected);
    }

    // Two of the three cast votes are for the traitor; divided by the four players it would be a half.
    [Fact]
    public void Traitor_vote_rate_divides_the_votes_for_the_traitor_by_the_cast_votes_so_an_abstained_player_does_not_lower_it()
    {
        var game = CreateFinishedGame([1, 0, Abstained, 0], 0);

        var rate = game.Outcome()!.TraitorVoteRate();

        rate.Should().BeApproximately(2.0 / 3, 1e-9);
    }

    [Fact]
    public void Game_in_which_nobody_voted_has_no_traitor_vote_rate_instead_of_zero()
    {
        var game = CreateFinishedGame([Abstained, Abstained, Abstained, Abstained], 0);

        var rate = game.Outcome()!.TraitorVoteRate();

        rate.Should().BeNull();
    }
}
