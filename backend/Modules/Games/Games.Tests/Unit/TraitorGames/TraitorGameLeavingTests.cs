using FluentAssertions;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorGameLeavingTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartedAt = Now.AddSeconds(20);
    private static readonly DateTime DuringTasks = StartedAt.AddMinutes(1);
    // The traitor may be away for 2 min; the task phase lasts 10 min and the voting 3 min.
    private static readonly TraitorGameSettings Settings = new(
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromSeconds(60),
        TimeSpan.FromMinutes(2),
        2,
        TimeSpan.FromMinutes(3),
        TimeSpan.FromMinutes(2),
        300);
    private static readonly DateTime PlannedTasksEnd = StartedAt + Settings.TaskPhaseDuration;
    private static readonly DateTime PlannedVotingEnd = PlannedTasksEnd + Settings.VotingDuration;
    private static readonly DateTime DuringVoting = PlannedTasksEnd.AddSeconds(10);

    private static readonly IReadOnlyList<Guid> Players = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
    private static readonly Guid Traitor = Players[1];

    private static TraitorGame CreateGameInTaskPhase()
    {
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), Players, Settings, Now);
        foreach (var player in Players)
        {
            game.Accept(player, Now.AddSeconds(10));
        }
        var points = Players.Select(_ => new TraitorTaskPoint(Guid.NewGuid(), [0])).ToList();
        game.Start(Players, Traitor, points, StartedAt);
        return game;
    }

    private static TraitorGame CreateGameInVoting()
    {
        var game = CreateGameInTaskPhase();
        game.StartVotingIfDue(PlannedTasksEnd);
        return game;
    }

    private static void AnswerAllTasks(TraitorGame game, Guid playerId, DateTime now)
    {
        foreach (var task in game.Players.Single(player => player.PlayerId == playerId).Tasks)
        {
            game.AnswerTask(playerId, task.QuizId, new TraitorTaskAnswer(0, true), now);
        }
    }

    private static TraitorGamePlayer PlayerOf(TraitorGame game, Guid playerId)
    {
        return game.Players.Single(player => player.PlayerId == playerId);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void Traitor_who_has_not_voted_cancels_the_game_only_when_away_for_more_than_two_minutes(int secondsAfterLimit, bool expected)
    {
        var game = CreateGameInTaskPhase();
        game.RecordPresence(Traitor, DuringTasks);

        var isCancelled = game.CancelIfTraitorGone(DuringTasks + Settings.TraitorAbsenceLimit + TimeSpan.FromSeconds(secondsAfterLimit));

        isCancelled.Should().Be(expected);
        game.Status.Should().Be(expected ? TraitorGameStatus.Cancelled : TraitorGameStatus.InProgress);
    }

    // The traitor never checked, so their absence counts from the start of the game.
    [Fact]
    public void Game_is_cancelled_at_the_end_of_the_allowed_absence_however_late_the_check_comes()
    {
        var game = CreateGameInTaskPhase();

        game.CancelIfTraitorGone(StartedAt.AddMinutes(7));

        game.CancelledAt.Should().Be(StartedAt + Settings.TraitorAbsenceLimit);
        game.Outcome().Should().BeNull();
    }

    // The allowed absence ends a second before the end of the voting, exactly at it, or a second after it.
    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void Check_after_the_end_of_the_voting_cancels_the_game_only_when_the_absence_ran_out_before_that_end(int secondsAfterVotingEnd, bool expected)
    {
        var game = CreateGameInVoting();
        game.RecordPresence(Traitor, PlannedVotingEnd - Settings.TraitorAbsenceLimit + TimeSpan.FromSeconds(secondsAfterVotingEnd));

        var isCancelled = game.CancelIfTraitorGone(PlannedVotingEnd.AddMinutes(5));

        isCancelled.Should().Be(expected);
    }

    [Fact]
    public void Traitor_who_voted_and_then_disappeared_does_not_cancel_the_game()
    {
        var game = CreateGameInVoting();
        game.RecordPresence(Traitor, DuringVoting);
        game.CastVote(Traitor, Players[0], DuringVoting);

        var isCancelled = game.CancelIfTraitorGone(DuringVoting + Settings.TraitorAbsenceLimit + TimeSpan.FromSeconds(1));

        isCancelled.Should().BeFalse();
        game.IsPlaying(Traitor).Should().BeTrue();
    }

    // Only the traitor checks.
    [Fact]
    public void Player_of_the_team_who_does_not_check_neither_cancels_the_game_nor_leaves_it()
    {
        var game = CreateGameInTaskPhase();
        game.RecordPresence(Traitor, StartedAt.AddMinutes(5));

        var isCancelled = game.CancelIfTraitorGone(StartedAt.AddMinutes(6));

        isCancelled.Should().BeFalse();
        game.Players.Should().OnlyContain(player => player.LeftAt == null);
    }

    [Fact]
    public void When_the_last_player_with_unanswered_tasks_leaves_the_voting_starts_at_once()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, Players[0], DuringTasks);
        AnswerAllTasks(game, Traitor, DuringTasks);
        AnswerAllTasks(game, Players[2], DuringTasks);
        var leftAt = DuringTasks.AddSeconds(30);
        game.Leave(Players[3], leftAt);

        game.StartVotingIfDue(leftAt);

        game.Status.Should().Be(TraitorGameStatus.Voting);
        game.VotingStartedAt.Should().Be(leftAt);
    }

    // The three others answered everything early, so without the player who leaves the task phase would have ended then.
    [Fact]
    public void Leaving_after_the_voting_started_does_not_move_its_start()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, Players[0], DuringTasks);
        AnswerAllTasks(game, Traitor, DuringTasks);
        AnswerAllTasks(game, Players[2], DuringTasks);
        game.StartVotingIfDue(PlannedTasksEnd);
        game.Leave(Players[3], DuringVoting);

        game.FinishVotingIfDue(PlannedVotingEnd.AddSeconds(-1));

        game.Status.Should().Be(TraitorGameStatus.Voting);
        game.VotingStartedAt.Should().Be(PlannedTasksEnd);
        game.VotingEndsAt().Should().Be(PlannedVotingEnd);
    }

    [Fact]
    public void Vote_for_a_player_who_leaves_afterwards_still_counts()
    {
        var game = CreateGameInVoting();
        game.CastVote(Players[0], Players[3], DuringVoting);
        game.CastVote(Players[2], Traitor, DuringVoting);
        game.Leave(Players[3], DuringVoting.AddSeconds(10));

        game.FinishVotingIfDue(PlannedVotingEnd);

        PlayerOf(game, Players[0]).Vote.Should().Be(new TraitorVote(Players[3]));
        game.Outcome()!.IsTraitorFound().Should().BeFalse();
    }

    [Theory]
    [InlineData(true, TraitorGameStatus.Voting)]
    [InlineData(false, TraitorGameStatus.Finished)]
    public void Voting_finishes_once_everyone_still_in_the_game_has_voted(bool oneVoteIsMissing, TraitorGameStatus expected)
    {
        var game = CreateGameInVoting();
        game.CastVote(Players[0], Traitor, DuringVoting);
        game.CastVote(Traitor, Players[0], DuringVoting);
        if (!oneVoteIsMissing)
        {
            game.CastVote(Players[2], Traitor, DuringVoting);
        }
        game.Leave(Players[3], DuringVoting.AddSeconds(10));

        game.FinishVotingIfDue(DuringVoting.AddSeconds(10));

        game.Status.Should().Be(expected);
    }

    // Player 3 solved both of their tasks and player 2 none of theirs before leaving; player 0 stays and solves none.
    [Fact]
    public void Tasks_of_players_who_left_stay_tasks_of_the_team()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, Players[3], DuringTasks);
        game.Leave(Players[3], DuringTasks.AddSeconds(10));
        game.Leave(Players[2], DuringTasks.AddSeconds(10));
        game.StartVotingIfDue(PlannedTasksEnd);
        game.FinishVotingIfDue(PlannedVotingEnd);

        var outcome = game.Outcome()!;

        outcome.TeamTaskCount().Should().Be(6);
        outcome.SolvedTeamTaskCount().Should().Be(2);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(0, true)]
    public void Game_a_player_of_the_team_left_is_active_only_for_the_others(int askingPlayer, bool expected)
    {
        var game = CreateGameInTaskPhase();
        game.Leave(Players[2], DuringTasks);

        var isActive = game.IsActiveFor(Players[askingPlayer], DuringTasks.AddSeconds(1));

        isActive.Should().Be(expected);
    }

    // No check came after the start, so nothing has cancelled the game yet.
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Game_whose_traitor_is_gone_is_not_active_even_before_a_check_cancels_it(int secondsAfterLimit, bool expected)
    {
        var game = CreateGameInTaskPhase();

        var isActive = game.IsActiveFor(Players[0], StartedAt + Settings.TraitorAbsenceLimit + TimeSpan.FromSeconds(secondsAfterLimit));

        isActive.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Cancelled_game_is_active_neither_for_the_team_nor_for_the_traitor(int askingPlayer)
    {
        var game = CreateGameInTaskPhase();
        game.Leave(Traitor, DuringTasks);

        var isActive = game.IsActiveFor(Players[askingPlayer], DuringTasks.AddSeconds(1));

        isActive.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Player_of_any_role_cannot_leave_after_voting(int leavingPlayer)
    {
        var game = CreateGameInVoting();
        game.CastVote(Players[leavingPlayer], Players[2], DuringVoting);

        var leaving = () => game.Leave(Players[leavingPlayer], DuringVoting.AddSeconds(10));

        leaving.Should().Throw<DomainException>();
        game.Status.Should().Be(TraitorGameStatus.Voting);
        PlayerOf(game, Players[leavingPlayer]).LeftAt.Should().BeNull();
    }

    [Fact]
    public void Offer_that_has_not_started_cannot_be_left()
    {
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), Players, Settings, Now);
        game.Accept(Players[0], Now.AddSeconds(10));

        var leaving = () => game.Leave(Players[0], Now.AddSeconds(20));

        leaving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cancelled_game_cannot_be_left()
    {
        var game = CreateGameInTaskPhase();
        game.Leave(Traitor, DuringTasks);

        var leaving = () => game.Leave(Players[0], DuringTasks.AddSeconds(10));

        leaving.Should().Throw<DomainException>();
        game.CancelledAt.Should().Be(DuringTasks);
    }

    // No check has finished the voting yet.
    [Fact]
    public void Game_whose_voting_has_ended_cannot_be_left()
    {
        var game = CreateGameInVoting();

        var leaving = () => game.Leave(Traitor, PlannedVotingEnd);

        leaving.Should().Throw<DomainException>();
        game.Status.Should().Be(TraitorGameStatus.Voting);
    }

    [Fact]
    public void Second_leaving_of_the_same_player_is_rejected_and_the_time_of_the_first_one_stays()
    {
        var game = CreateGameInTaskPhase();
        game.Leave(Players[2], DuringTasks);

        var leaving = () => game.Leave(Players[2], DuringTasks.AddSeconds(10));

        leaving.Should().Throw<DomainException>();
        PlayerOf(game, Players[2]).LeftAt.Should().Be(DuringTasks);
    }

    [Fact]
    public void Vote_for_a_player_who_left_is_rejected_and_the_voter_can_still_vote_for_another_one()
    {
        var game = CreateGameInVoting();
        game.Leave(Players[3], DuringVoting);
        var rejectedVote = () => game.CastVote(Players[0], Players[3], DuringVoting.AddSeconds(10));
        rejectedVote.Should().Throw<DomainException>();

        game.CastVote(Players[0], Traitor, DuringVoting.AddSeconds(20));

        PlayerOf(game, Players[0]).Vote.Should().Be(new TraitorVote(Traitor));
    }
}
