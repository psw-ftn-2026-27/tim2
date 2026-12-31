using FluentAssertions;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorPointLockingTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartedAt = Now.AddSeconds(20);
    private static readonly DateTime DuringTasks = StartedAt.AddMinutes(1);
    // Locks start 60 s after the activation and last 2 min; the traitor has two of them.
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

    // The first player of the order gets the points 0 and 1; point 2 belongs to the second player, the traitor, and
    // to the third one.
    private static readonly IReadOnlyList<Guid> Players = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
    private static readonly IReadOnlyList<TraitorTaskPoint> Points =
        Enumerable.Range(0, 4).Select(_ => new TraitorTaskPoint(Guid.NewGuid(), [0])).ToList();
    private static readonly Guid Traitor = Players[1];

    private static TraitorGame CreateGameInTaskPhase()
    {
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), Players, Settings, Now);
        foreach (var player in Players)
        {
            game.Accept(player, Now.AddSeconds(10));
        }
        game.Start(Players, Traitor, Points, StartedAt);
        return game;
    }

    private static void LockAlone(TraitorGame game, int pointIndex, DateTime now)
    {
        game.LockPoint(Traitor, Points[pointIndex].QuizId, [Traitor], now);
    }

    private static void AnswerAllTasks(TraitorGame game, DateTime now)
    {
        foreach (var player in game.Players)
        {
            foreach (var task in player.Tasks)
            {
                game.AnswerTask(player.PlayerId, task.QuizId, new TraitorTaskAnswer(0, true), now);
            }
        }
    }

    private static void OpenOrAnswer(TraitorGame game, bool opening, Guid playerId, Guid quizId, DateTime now)
    {
        if (opening)
        {
            game.OpenTask(playerId, quizId, now);
        }
        else
        {
            game.AnswerTask(playerId, quizId, new TraitorTaskAnswer(0, true), now);
        }
    }

    private static TraitorTaskAnswer? AnswerOf(TraitorGame game, Guid playerId, Guid quizId)
    {
        return game.Players.Single(player => player.PlayerId == playerId).Tasks.Single(task => task.QuizId == quizId).Answer;
    }

    private static void AnswerAllTasks(TraitorGame game, DateTime now, Func<Guid, bool> onPoint)
    {
        foreach (var player in game.Players)
        {
            foreach (var task in player.Tasks.Where(task => onPoint(task.QuizId)))
            {
                game.AnswerTask(player.PlayerId, task.QuizId, new TraitorTaskAnswer(0, true), now);
            }
        }
    }

    [Fact]
    public void Lock_remembers_the_point_a_start_60_seconds_after_the_activation_an_end_2_minutes_later_and_the_players_in_range()
    {
        var game = CreateGameInTaskPhase();

        game.LockPoint(Traitor, Points[0].QuizId, [Traitor, Players[0]], DuringTasks);

        var pointLock = game.PointLocks.Should().ContainSingle().Subject;
        pointLock.QuizId.Should().Be(Points[0].QuizId);
        pointLock.ActivatedAt.Should().Be(DuringTasks);
        pointLock.StartsAt.Should().Be(DuringTasks.AddSeconds(60));
        pointLock.EndsAt.Should().Be(DuringTasks.AddSeconds(180));
        pointLock.PlayersInRangeIds.Should().BeEquivalentTo([Traitor, Players[0]]);
        game.LastPointLockedAt.Should().Be(DuringTasks);
    }

    [Fact]
    public void Lock_does_not_record_a_player_in_range_who_left_the_game_before_the_activation()
    {
        var game = CreateGameInTaskPhase();
        game.Leave(Players[0], DuringTasks);

        game.LockPoint(Traitor, Points[0].QuizId, [Traitor, Players[0]], DuringTasks.AddSeconds(10));

        game.PointLocks.Should().ContainSingle().Which.PlayersInRangeIds.Should().Equal(Traitor);
    }

    // The lock starts 60 s after the activation and lasts 2 min.
    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    [InlineData(179, true)]
    [InlineData(180, false)]
    public void Players_in_range_at_the_start_of_a_lock_are_recorded_only_while_it_lasts(int secondsAfterActivation, bool expected)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);

        game.RecordPlayersAtLockStart(Points[0].QuizId, [Players[2]], DuringTasks.AddSeconds(secondsAfterActivation));

        var recordedIds = game.PointLocks.Should().ContainSingle().Which.PlayersInRangeAtStartIds;
        (recordedIds is not null).Should().Be(expected);
        game.PointLocks[0].PlayersInRangeIds.Should().Equal(Traitor);
    }

    [Fact]
    public void Later_record_does_not_change_the_first_one_even_when_nobody_was_in_range()
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);
        game.RecordPlayersAtLockStart(Points[0].QuizId, [], DuringTasks.AddSeconds(65));

        game.RecordPlayersAtLockStart(Points[0].QuizId, [Players[2]], DuringTasks.AddSeconds(75));

        game.PointLocks.Should().ContainSingle().Which.PlayersInRangeAtStartIds.Should().BeEmpty();
        game.LastLockStartRecordedAt.Should().Be(DuringTasks.AddSeconds(65));
    }

    [Fact]
    public void Player_who_left_before_the_start_of_a_lock_is_not_recorded_at_it()
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);
        game.Leave(Players[0], DuringTasks.AddSeconds(30));

        game.RecordPlayersAtLockStart(Points[0].QuizId, [Players[0], Players[2]], DuringTasks.AddSeconds(65));

        game.PointLocks.Should().ContainSingle().Which.PlayersInRangeAtStartIds.Should().Equal(Players[2]);
    }

    // Everyone answered before or after the start of the lock, and the check that starts the voting comes later.
    [Theory]
    [InlineData(59, false)]
    [InlineData(61, true)]
    public void Start_of_a_lock_is_recorded_only_when_it_came_before_the_end_of_the_task_phase(int secondsUntilLastAnswer, bool expected)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 3, DuringTasks);
        AnswerAllTasks(game, DuringTasks.AddSeconds(10), quizId => quizId == Points[3].QuizId);
        AnswerAllTasks(game, DuringTasks.AddSeconds(secondsUntilLastAnswer), quizId => quizId != Points[3].QuizId);

        var points = game.PointsAwaitingStartRecord(DuringTasks.AddSeconds(65));

        points.Contains(Points[3].QuizId).Should().Be(expected);
    }

    [Theory]
    [InlineData(false, true, true, 1)]
    [InlineData(true, false, true, 1)]
    [InlineData(true, true, false, 1)]
    [InlineData(true, true, true, 10)]
    public void Lock_by_another_player_on_a_point_outside_the_game_out_of_range_or_after_the_task_phase_is_rejected(
        bool byTraitor, bool pointOfGame, bool inRange, int minutesAfterStart)
    {
        var game = CreateGameInTaskPhase();
        var playerId = byTraitor ? Traitor : Players[0];
        var quizId = pointOfGame ? Points[0].QuizId : Guid.NewGuid();
        List<Guid> playersInRange = inRange ? [playerId] : [Players[2]];

        var locking = () => game.LockPoint(playerId, quizId, playersInRange, StartedAt.AddMinutes(minutesAfterStart));

        locking.Should().Throw<DomainException>();
        game.PointLocks.Should().BeEmpty();
    }

    [Fact]
    public void Point_cannot_be_locked_once_all_locks_are_used()
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);
        LockAlone(game, 1, DuringTasks);

        var refusal = game.Locks().LockRefusalReason(Points[2].QuizId, DuringTasks.AddMinutes(5));

        refusal.Should().Be(TraitorLockRefusal.NoLocksLeft);
    }

    [Theory]
    [InlineData(0, TraitorLockRefusal.PointLockedOrPending)]
    [InlineData(59, TraitorLockRefusal.PointLockedOrPending)]
    [InlineData(60, TraitorLockRefusal.PointLockedOrPending)]
    [InlineData(179, TraitorLockRefusal.PointLockedOrPending)]
    [InlineData(180, null)]
    public void Same_point_can_be_locked_again_only_from_the_end_of_its_lock(int secondsAfterActivation, TraitorLockRefusal? expected)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);

        var refusal = game.Locks().LockRefusalReason(Points[0].QuizId, DuringTasks.AddSeconds(secondsAfterActivation));

        refusal.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1, null)]
    [InlineData(0, TraitorLockRefusal.TooLate)]
    public void Lock_that_would_start_at_the_end_of_the_task_phase_is_too_late_and_a_moment_before_is_not(
        int secondsAfterStartAtEnd, TraitorLockRefusal? expected)
    {
        var game = CreateGameInTaskPhase();
        var activatedAt = PlannedTasksEnd - Settings.LockDelay + TimeSpan.FromSeconds(secondsAfterStartAtEnd);

        var refusal = game.Locks().LockRefusalReason(Points[0].QuizId, activatedAt);

        refusal.Should().Be(expected);
    }

    [Fact]
    public void Lock_is_too_late_once_everyone_has_answered()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, DuringTasks);

        var refusal = game.Locks().LockRefusalReason(Points[0].QuizId, DuringTasks.AddSeconds(1));

        refusal.Should().Be(TraitorLockRefusal.TooLate);
    }

    [Theory]
    [InlineData(0, 61)]
    [InlineData(1, 541)]
    public void Lock_of_a_pending_point_or_one_too_late_to_start_is_rejected_and_nothing_is_added(int pointIndex, int secondsAfterStart)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);

        var locking = () => LockAlone(game, pointIndex, StartedAt.AddSeconds(secondsAfterStart));

        locking.Should().Throw<DomainException>();
        game.PointLocks.Should().ContainSingle();
    }

    [Fact]
    public void Lock_after_all_locks_are_used_is_rejected_and_nothing_is_added()
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);
        LockAlone(game, 1, DuringTasks);

        var locking = () => LockAlone(game, 2, DuringTasks.AddMinutes(5));

        locking.Should().Throw<DomainException>();
        game.PointLocks.Should().HaveCount(2);
    }

    // Point 2 is a task of the traitor and of the third player.
    [Theory]
    [InlineData(true, 59)]
    [InlineData(false, 59)]
    [InlineData(true, 180)]
    [InlineData(false, 180)]
    public void Task_on_the_point_can_be_solved_before_its_lock_starts_and_from_its_end(bool opening, int secondsAfterActivation)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 2, DuringTasks);

        var solving = () => OpenOrAnswer(game, opening, Players[2], Points[2].QuizId, DuringTasks.AddSeconds(secondsAfterActivation));

        solving.Should().NotThrow();
    }

    [Theory]
    [InlineData(true, false, 60)]
    [InlineData(false, false, 60)]
    [InlineData(false, false, 179)]
    [InlineData(true, true, 90)]
    [InlineData(false, true, 90)]
    public void Task_on_a_locked_point_is_rejected_also_for_the_traitor_and_stays_without_an_answer(
        bool opening, bool byTraitor, int secondsAfterActivation)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 2, DuringTasks);
        var playerId = byTraitor ? Traitor : Players[2];

        var solving = () => OpenOrAnswer(game, opening, playerId, Points[2].QuizId, DuringTasks.AddSeconds(secondsAfterActivation));

        solving.Should().Throw<DomainException>();
        AnswerOf(game, playerId, Points[2].QuizId).Should().BeNull();
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void Pending_lock_is_not_among_the_started_ones(int secondsAfterActivation, bool expectedStarted)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, DuringTasks);

        var startedLocks = game.Locks().StartedLocks(DuringTasks.AddSeconds(secondsAfterActivation));

        startedLocks.Any().Should().Be(expectedStarted);
    }

    // The second lock would start 10 s after everyone answered, so it never starts, but it is used up.
    [Fact]
    public void Lock_that_did_not_start_before_the_early_end_of_the_task_phase_is_not_started_but_still_used_up()
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 2, DuringTasks);
        LockAlone(game, 3, DuringTasks.AddSeconds(150));
        AnswerAllTasks(game, DuringTasks.AddSeconds(200));

        var startedLocks = game.Locks().StartedLocks(DuringTasks.AddMinutes(5));

        startedLocks.Select(pointLock => pointLock.QuizId).Should().Equal(Points[2].QuizId);
        game.Locks().RemainingLocks().Should().Be(0);
    }

    // The lock starts a second before the planned end of the task phase and would last two more minutes.
    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(60, false)]
    public void No_lock_lasts_once_the_task_phase_has_ended_even_before_its_own_end(int secondsAfterTasksEnd, bool expectedActive)
    {
        var game = CreateGameInTaskPhase();
        LockAlone(game, 0, PlannedTasksEnd.AddSeconds(-61));

        var activeLock = game.Locks().ActiveLock(Points[0].QuizId, PlannedTasksEnd.AddSeconds(secondsAfterTasksEnd));

        (activeLock is not null).Should().Be(expectedActive);
    }
}
