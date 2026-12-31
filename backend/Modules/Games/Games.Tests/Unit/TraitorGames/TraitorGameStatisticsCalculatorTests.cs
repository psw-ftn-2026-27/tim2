using FluentAssertions;
using Games.Domain.TraitorGames;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorGameStatisticsCalculatorTests
{
    private const int Traitor = 0;
    private const int Abstained = -1;
    private const double Precision = 1e-9;
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private readonly TraitorGameStatisticsCalculator _calculator = new();

    private static List<Guid> CreatePlayers(int count)
    {
        return Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();
    }

    private static TraitorGame CreateGameInProgress(List<Guid> players)
    {
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), players, TraitorGameSettings.Default, Now);
        foreach (var player in players)
        {
            game.Accept(player, Now.AddSeconds(10));
        }
        var points = players.Select(_ => new TraitorTaskPoint(Guid.NewGuid(), [0])).ToList();
        game.Start(players, players[Traitor], points, Now.AddSeconds(20));
        return game;
    }

    // The traitor is at place 0. The first solvedTeamTasks tasks of the team are solved and the rest are answered
    // wrong. votes[i] is the place of the player whom player i votes for.
    private static TraitorGame CreateFinishedGame(int playerCount, int solvedTeamTasks, int[] votes)
    {
        var players = CreatePlayers(playerCount);
        var game = CreateGameInProgress(players);

        var teamTasks = game.Players.Where(player => player.PlayerId != players[Traitor])
            .SelectMany(player => player.Tasks.Select(task => (player.PlayerId, task.QuizId)))
            .ToList();
        for (var index = 0; index < teamTasks.Count; index++)
        {
            game.AnswerTask(teamTasks[index].PlayerId, teamTasks[index].QuizId, new TraitorTaskAnswer(0, index < solvedTeamTasks), Now.AddMinutes(1));
        }

        game.StartVotingIfDue(game.TasksEndAt!.Value);
        var votedAt = game.VotingEndsAt()!.Value.AddSeconds(-1);
        for (var voter = 0; voter < votes.Length; voter++)
        {
            if (votes[voter] != Abstained)
            {
                game.CastVote(players[voter], players[votes[voter]], votedAt);
            }
        }
        game.FinishVotingIfDue(game.VotingEndsAt()!.Value);
        return game;
    }

    // Votes for the traitor 1/4, 3/5, 4/5 and none; the traitor is found in the second and the third game. In the
    // third the team solved too few tasks, so the traitor wins there too.
    private static List<TraitorGame> FourFinishedGames()
    {
        return
        [
            CreateFinishedGame(4, 3, [1, 0, 1, 1]),
            CreateFinishedGame(5, 6, [1, 0, 0, 0, 1]),
            CreateFinishedGame(6, 2, [1, 0, 0, 0, 0, Abstained]),
            CreateFinishedGame(5, 4, [Abstained, Abstained, Abstained, Abstained, Abstained])
        ];
    }

    private static void FinishAtThePlannedEnds(TraitorGame game)
    {
        game.StartVotingIfDue(game.TasksEndAt!.Value);
        game.FinishVotingIfDue(game.VotingEndsAt()!.Value);
    }

    // Every lock starts in the task phase; onlyTraitorInRange[i] tells whether the traitor was alone at the i-th one.
    private static TraitorGame CreateFinishedGameWithStartedLocks(params bool[] onlyTraitorInRange)
    {
        var players = CreatePlayers(4);
        var game = CreateGameInProgress(players);
        var points = game.Players.SelectMany(player => player.Tasks).Select(task => task.QuizId).Distinct().ToList();
        for (var index = 0; index < onlyTraitorInRange.Length; index++)
        {
            List<Guid> playersInRange = onlyTraitorInRange[index] ? [players[Traitor]] : [players[Traitor], players[1]];
            game.LockPoint(players[Traitor], points[index], playersInRange, Now.AddMinutes(1 + index));
        }
        FinishAtThePlannedEnds(game);
        return game;
    }

    // The first lock, with the traitor alone, lasts from the second to the fourth minute. Everyone answers in the
    // fifth minute, so the second lock, with another player in range, would start only after the task phase.
    private static TraitorGame CreateFinishedGameEndedEarlyWithALockThatNeverStarted()
    {
        var players = CreatePlayers(4);
        var game = CreateGameInProgress(players);
        var points = game.Players.SelectMany(player => player.Tasks).Select(task => task.QuizId).Distinct().ToList();
        game.LockPoint(players[Traitor], points[0], [players[Traitor]], Now.AddMinutes(1));
        game.LockPoint(players[Traitor], points[1], [players[Traitor], players[1]], Now.AddSeconds(270));
        foreach (var player in game.Players)
        {
            foreach (var task in player.Tasks)
            {
                game.AnswerTask(player.PlayerId, task.QuizId, new TraitorTaskAnswer(0, true), Now.AddMinutes(5));
            }
        }
        game.StartVotingIfDue(Now.AddMinutes(5));
        game.FinishVotingIfDue(game.VotingEndsAt()!.Value);
        return game;
    }

    private static List<TraitorGame> UnfinishedGames()
    {
        var offered = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), CreatePlayers(4), TraitorGameSettings.Default, Now);

        var inProgress = CreateGameInProgress(CreatePlayers(4));

        var votingPlayers = CreatePlayers(4);
        var voting = CreateGameInProgress(votingPlayers);
        voting.StartVotingIfDue(voting.TasksEndAt!.Value);
        voting.CastVote(votingPlayers[1], votingPlayers[Traitor], voting.TasksEndAt!.Value.AddSeconds(1));

        var failedPlayers = CreatePlayers(4);
        var failed = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), failedPlayers, TraitorGameSettings.Default, Now);
        failed.Decline(failedPlayers[0], Now.AddSeconds(10));

        return [offered, inProgress, voting, failed];
    }

    private static TraitorGame CreateCancelledGame()
    {
        var players = CreatePlayers(4);
        var game = CreateGameInProgress(players);
        game.Leave(players[Traitor], Now.AddMinutes(1));
        return game;
    }

    private static void ShouldBeStatisticsOfFourFinishedGames(TraitorGameStatistics statistics)
    {
        statistics.TraitorWinRate.Should().BeApproximately(0.75, Precision);
        statistics.TraitorFoundRate.Should().BeApproximately(0.5, Precision);
        statistics.AverageSolvedTeamTaskRate.Should().BeApproximately(0.4875, Precision);
        statistics.AverageTraitorVoteRate.Should().BeApproximately(0.55, Precision);
        statistics.AveragePlayerCount.Should().BeApproximately(5, Precision);
        statistics.TraitorAloneInRangeLockRate.Should().BeNull();
    }

    [Fact]
    public void Statistics_of_finished_games_average_per_game_and_a_game_without_votes_is_left_out_only_of_the_vote_rate()
    {
        var games = FourFinishedGames();

        var statistics = _calculator.Calculate(games);

        ShouldBeStatisticsOfFourFinishedGames(statistics);
    }

    [Fact]
    public void Offered_in_progress_voting_and_failed_games_do_not_change_the_statistics()
    {
        var games = FourFinishedGames().Concat(UnfinishedGames()).ToList();

        var statistics = _calculator.Calculate(games);

        ShouldBeStatisticsOfFourFinishedGames(statistics);
        statistics.CancelledGameRate.Should().BeApproximately(0, Precision);
    }

    // One cancelled game and four finished ones.
    [Fact]
    public void Cancelled_games_change_only_the_rate_of_cancelled_games()
    {
        var games = FourFinishedGames().Append(CreateCancelledGame()).ToList();

        var statistics = _calculator.Calculate(games);

        ShouldBeStatisticsOfFourFinishedGames(statistics);
        statistics.CancelledGameRate.Should().BeApproximately(0.2, Precision);
    }

    [Fact]
    public void With_only_cancelled_games_their_rate_is_one_and_the_other_values_are_empty()
    {
        List<TraitorGame> games = [CreateCancelledGame()];

        var statistics = _calculator.Calculate(games);

        statistics.Should().Be(new TraitorGameStatistics { CancelledGameRate = 1 });
    }

    [Fact]
    public void Without_finished_and_cancelled_games_all_values_are_empty_instead_of_zero()
    {
        var games = UnfinishedGames();

        var statistics = _calculator.Calculate(games);

        statistics.Should().Be(new TraitorGameStatistics());
    }

    // The team solved 3/6 and 4/8 tasks, so the traitor wins both games without being found.
    [Fact]
    public void When_no_finished_game_has_a_vote_only_the_vote_rate_is_empty()
    {
        List<TraitorGame> games =
        [
            CreateFinishedGame(4, 3, [Abstained, Abstained, Abstained, Abstained]),
            CreateFinishedGame(5, 4, [Abstained, Abstained, Abstained, Abstained, Abstained])
        ];

        var statistics = _calculator.Calculate(games);

        statistics.TraitorWinRate.Should().BeApproximately(1, Precision);
        statistics.TraitorFoundRate.Should().BeApproximately(0, Precision);
        statistics.AverageSolvedTeamTaskRate.Should().BeApproximately(0.5, Precision);
        statistics.AverageTraitorVoteRate.Should().BeNull();
        statistics.AveragePlayerCount.Should().BeApproximately(4.5, Precision);
    }

    // An average per game would give 3/4.
    [Fact]
    public void Rate_of_locks_with_only_the_traitor_in_range_is_over_the_locks_of_all_games_together()
    {
        List<TraitorGame> games = [CreateFinishedGameWithStartedLocks(true, false), CreateFinishedGameWithStartedLocks(true)];

        var statistics = _calculator.Calculate(games);

        statistics.TraitorAloneInRangeLockRate.Should().BeApproximately(2.0 / 3, Precision);
    }

    [Fact]
    public void Lock_that_never_started_is_left_out_of_the_rate_of_locks_with_only_the_traitor_in_range()
    {
        List<TraitorGame> games = [CreateFinishedGameEndedEarlyWithALockThatNeverStarted()];

        var statistics = _calculator.Calculate(games);

        statistics.TraitorAloneInRangeLockRate.Should().BeApproximately(1, Precision);
    }
}
