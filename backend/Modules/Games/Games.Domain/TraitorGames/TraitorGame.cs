using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The offer of a Traitor game and the game itself: the players, their answers and the deadlines stay the same
// from the offer to the end of the game.
public sealed class TraitorGame : AggregateRoot
{
    public const int MinimumPlayers = 4;
    public const int MinimumPoints = 4;
    private static readonly TimeSpan LateRequestLimit = TimeSpan.FromMinutes(1);

    private readonly List<TraitorGamePlayer> _players = [];
    private readonly List<TraitorPointLock> _pointLocks = [];

    public Guid ChallengeId { get; private set; }
    public Guid RunId { get; private set; }
    public TraitorGameStatus Status { get; private set; }
    public TraitorGameFailureReason? FailureReason { get; private set; }
    public DateTime OfferEndsAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? TasksEndAt { get; private set; }
    public Guid? TraitorId { get; private set; }
    // Every answer changes the game's own row, so the concurrency token of that row makes the second of two
    // simultaneous answers fail, and the next answer sees the first one.
    public DateTime? LastAnsweredAt { get; private set; }
    // The same for the answers to tasks, which change only a task's row. It is never returned to the players,
    // so they cannot see when someone else answered.
    public DateTime? LastTaskAnsweredAt { get; private set; }
    // The actual end of the task phase, not the time of the check that noticed it.
    public DateTime? VotingStartedAt { get; private set; }
    // The votes too change only a player's row, so without this a vote and the end of the voting could both pass.
    public DateTime? LastVotedAt { get; private set; }
    // The locks too are stored in their own table, so without this two simultaneous locks could both pass the number
    // of locks and the check that the point is not locked yet.
    public DateTime? LastPointLockedAt { get; private set; }
    public TraitorGameSettings Settings { get; private set; }
    public IReadOnlyList<TraitorGamePlayer> Players => _players;
    // Every lock the traitor activated, also those that have not started and those that never will.
    public IReadOnlyList<TraitorPointLock> PointLocks => _pointLocks;

    private TraitorGame()
    {
        Settings = null!;
    }

    // The offer goes to exactly the players who were in the run when it was solved; nobody can join later.
    public TraitorGame(Guid challengeId, Guid runId, IReadOnlyList<Guid> playerIds, TraitorGameSettings settings, DateTime now)
        : base(Guid.NewGuid())
    {
        if (settings is null)
        {
            throw new DomainException("A Traitor game requires its settings.");
        }
        if (playerIds is null || playerIds.Distinct().Count() != playerIds.Count)
        {
            throw new DomainException("Each player can be in a Traitor game offer only once.");
        }
        if (playerIds.Count < MinimumPlayers)
        {
            throw new DomainException($"A Traitor game offer needs at least {MinimumPlayers} players.");
        }

        ChallengeId = challengeId;
        RunId = runId;
        // A copy, because EF Core stores a value object as part of one owner and the same settings may be passed to many games.
        Settings = settings with { };
        Status = TraitorGameStatus.Offered;
        OfferEndsAt = now + settings.OfferDuration;
        _players.AddRange(playerIds.Select(playerId => new TraitorGamePlayer(playerId)));
    }

    public void Accept(Guid playerId, DateTime now)
    {
        EnsureOfferIsOpenAt(now);

        GetPlayer(playerId).Accept();
        LastAnsweredAt = now;
    }

    // The offer fails as soon as the declines leave fewer possible confirmations than a game needs.
    public void Decline(Guid playerId, DateTime now)
    {
        EnsureOfferIsOpenAt(now);

        GetPlayer(playerId).Decline();
        LastAnsweredAt = now;
        if (CountPlayers(TraitorGameResponse.Accepted) + CountPlayers(TraitorGameResponse.Pending) < MinimumPlayers)
        {
            Fail(TraitorGameFailureReason.NotEnoughPlayers);
        }
    }

    public bool IsReadyToStart(DateTime now)
    {
        var everyoneAnswered = CountPlayers(TraitorGameResponse.Pending) == 0;
        return Status == TraitorGameStatus.Offered
            && (everyoneAnswered || now >= OfferEndsAt)
            && CountPlayers(TraitorGameResponse.Accepted) >= MinimumPlayers;
    }

    // An offer that ended without enough confirmations fails for lack of players. One with enough confirmations
    // fails only when its first request after the end comes more than a minute late. Any other state stays as it is.
    public void FailIfCannotStart(DateTime now)
    {
        if (Status != TraitorGameStatus.Offered || now < OfferEndsAt)
        {
            return;
        }

        if (CountPlayers(TraitorGameResponse.Accepted) < MinimumPlayers)
        {
            Fail(TraitorGameFailureReason.NotEnoughPlayers);
        }
        else if (now > OfferEndsAt + LateRequestLimit)
        {
            Fail(TraitorGameFailureReason.StartedTooLate);
        }
    }

    // The tasks come from TraitorTaskAssignment; a game already in progress stays as it is.
    public void Start(IReadOnlyList<Guid> playerOrder, Guid traitorId, IReadOnlyList<TraitorTaskPoint> points, DateTime now)
    {
        if (Status == TraitorGameStatus.InProgress)
        {
            return;
        }
        EnsureCanStart(playerOrder, traitorId, points, now);
        if (points.Count < MinimumPoints)
        {
            Fail(TraitorGameFailureReason.NotEnoughQuizzes);
            return;
        }

        foreach (var task in new TraitorTaskAssignment(playerOrder, points).Assign())
        {
            GetPlayer(task.PlayerId).AddTask(task.QuizId, task.QuestionIndex);
        }
        TraitorId = traitorId;
        StartedAt = now;
        TasksEndAt = now + Settings.TaskPhaseDuration;
        Status = TraitorGameStatus.InProgress;
    }

    // An offer is active for a player who accepted it until a minute after its end, and a started game until its
    // voting ends, even when no check has moved it to the voting or finished it yet. A finished or failed game is not.
    public bool IsActiveAt(DateTime now)
    {
        return Status switch
        {
            TraitorGameStatus.Offered => now <= OfferEndsAt + LateRequestLimit,
            TraitorGameStatus.InProgress => now < TaskPhaseEnd() + Settings.VotingDuration,
            TraitorGameStatus.Voting => now < VotingEndsAt(),
            _ => false
        };
    }

    // Tasks are opened and answered only while the game is in progress and its task phase has not ended.
    public bool IsInTaskPhase(DateTime now)
    {
        return Status == TraitorGameStatus.InProgress && now < TasksEndAt;
    }

    // Returns the index of the task's question and changes nothing, so opening the task again gives the same question.
    // The game checks only the phase and that the player plays; the rules of the task itself live in the player and the task.
    public int OpenTask(Guid playerId, Guid quizId, DateTime now)
    {
        var player = GetPlayerInTaskPhase(playerId, now);
        EnsurePointIsNotLocked(quizId, now);
        return player.OpenTask(quizId);
    }

    // Called only by TraitorTaskSolver, which checks the range and decides whether the answer is correct.
    // The traitor's answers are recorded the same way, since nothing here reads TraitorId.
    public void AnswerTask(Guid playerId, Guid quizId, TraitorTaskAnswer answer, DateTime now)
    {
        var player = GetPlayerInTaskPhase(playerId, now);
        EnsurePointIsNotLocked(quizId, now);
        player.AnswerTask(quizId, answer);
        LastTaskAnsweredAt = now;
    }

    // Called only by TraitorPointLocker, which decides who is in range of the point. Nothing here checks that the
    // point is one of the traitor's own tasks, so the traitor may lock any point of the game.
    public void LockPoint(Guid playerId, Guid quizId, IReadOnlyList<Guid> playersInRangeIds, DateTime now)
    {
        EnsureCanLock(playerId, now);
        if (!Points().Contains(quizId))
        {
            throw new DomainException("You can lock only a point of this Traitor game.");
        }
        if (!playersInRangeIds.Contains(playerId))
        {
            throw new DomainException("You are outside the range of this point. Come closer to lock it.");
        }
        var refusal = LockRefusalReason(quizId, now);
        if (refusal is not null)
        {
            throw new DomainException(TraitorLockRefusalMessage.For(refusal.Value));
        }

        _pointLocks.Add(new TraitorPointLock(quizId, playersInRangeIds, Settings.LockDelay, Settings.LockDuration, now));
        LastPointLockedAt = now;
    }

    // Only the traitor locks, and only in the task phase; the points they can lock are shown under the same rule.
    public void EnsureCanLock(Guid playerId, DateTime now)
    {
        if (!IsInTaskPhase(now))
        {
            throw new DomainException("This Traitor game is not in its task phase.");
        }
        if (playerId != TraitorId)
        {
            throw new DomainException("Only the traitor can lock a point.");
        }
    }

    // The points of the game are the quizzes of the tasks of all its players.
    public IReadOnlyList<Guid> Points()
    {
        return _players.SelectMany(player => player.Tasks).Select(task => task.QuizId).Distinct().ToList();
    }

    // The lock on the point that is pending or lasts now; empty when there is none.
    public TraitorPointLock? PendingOrActiveLock(Guid quizId, DateTime now)
    {
        return _pointLocks.FirstOrDefault(pointLock => pointLock.QuizId == quizId && pointLock.IsPendingOrActive(now));
    }

    // Empty when nothing stands in the way. A lock that never started still counts as used.
    public TraitorLockRefusal? LockRefusalReason(Guid quizId, DateTime now)
    {
        if (_pointLocks.Count >= Settings.LockCount)
        {
            return TraitorLockRefusal.NoLocksLeft;
        }
        if (PendingOrActiveLock(quizId, now) is not null)
        {
            return TraitorLockRefusal.PointLockedOrPending;
        }
        // The actual end of the phase, so once everyone has answered no lock can start any more.
        var startsBeforeTaskPhaseEnds = now + Settings.LockDelay < TaskPhaseEnd();
        if (!startsBeforeTaskPhaseEnds)
        {
            return TraitorLockRefusal.TooLate;
        }
        return null;
    }

    public int RemainingLocks()
    {
        return Settings.LockCount - _pointLocks.Count;
    }

    // The locks everyone may see: those that have started. A lock that had not started by the end of the task phase,
    // also when the phase ended early, does not count.
    public IReadOnlyList<TraitorPointLock> StartedLocks(DateTime now)
    {
        return LocksStartedInTaskPhase().Where(pointLock => pointLock.StartsAt <= now).ToList();
    }

    // Empty when no lock on the point lasts now. Once the task phase has ended, also early, no lock lasts any more,
    // even when its end has not passed.
    public TraitorPointLock? ActiveLock(Guid quizId, DateTime now)
    {
        if (!(now < TaskPhaseEnd()))
        {
            return null;
        }
        return _pointLocks.FirstOrDefault(pointLock => pointLock.QuizId == quizId && pointLock.IsActive(now));
    }

    // The planned end of the voting; empty until the voting starts.
    public DateTime? VotingEndsAt()
    {
        return VotingStartedAt + Settings.VotingDuration;
    }

    // Any player's check may be the one that starts the voting, so a call that comes too early or again changes nothing.
    public void StartVotingIfDue(DateTime now)
    {
        if (Status != TraitorGameStatus.InProgress || now < TaskPhaseEnd())
        {
            return;
        }

        VotingStartedAt = TaskPhaseEnd();
        Status = TraitorGameStatus.Voting;
    }

    // The traitor votes like everyone else, and every rejection is the same for all players.
    public void CastVote(Guid playerId, Guid votedForPlayerId, DateTime now)
    {
        if (Status != TraitorGameStatus.Voting || now >= VotingEndsAt())
        {
            throw new DomainException("This Traitor game is not in its voting phase.");
        }
        EnsureIsPlaying(playerId);
        if (playerId == votedForPlayerId)
        {
            throw new DomainException("You cannot vote for yourself.");
        }
        if (!HasAccepted(votedForPlayerId))
        {
            throw new DomainException("You can vote only for a player of this Traitor game.");
        }

        GetPlayer(playerId).CastVote(votedForPlayerId);
        LastVotedAt = now;
    }

    // The voting ends once everyone has voted, and at its planned end at the latest. Like the start, it is safe to repeat.
    public void FinishVotingIfDue(DateTime now)
    {
        if (Status != TraitorGameStatus.Voting)
        {
            return;
        }

        var everyoneVoted = AcceptedPlayers().All(player => player.Vote is not null);
        if (everyoneVoted || now >= VotingEndsAt())
        {
            Status = TraitorGameStatus.Finished;
        }
    }

    // Empty until the game is finished, so the outcome cannot leak while the voting lasts.
    public TraitorGameOutcome? Outcome()
    {
        return Status == TraitorGameStatus.Finished
            ? new TraitorGameOutcome(AcceptedPlayers().ToList(), TraitorId!.Value, LocksStartedInTaskPhase().ToList())
            : null;
    }

    // Stricter than EnsureIsInOffer, which also lets in a player who declined the offer or did not answer it.
    public void EnsureIsPlaying(Guid playerId)
    {
        if (!HasAccepted(playerId))
        {
            throw new DomainException("You are not playing this Traitor game.");
        }
    }

    // Only a player of the offer may check it, whatever their answer.
    public void EnsureIsInOffer(Guid playerId)
    {
        GetPlayer(playerId);
    }

    public bool HasAccepted(Guid playerId)
    {
        return _players.Any(player => player.PlayerId == playerId && player.Response == TraitorGameResponse.Accepted);
    }

    private void EnsureCanStart(IReadOnlyList<Guid> playerOrder, Guid traitorId, IReadOnlyList<TraitorTaskPoint> points, DateTime now)
    {
        if (!IsReadyToStart(now))
        {
            throw new DomainException("This Traitor game cannot start now.");
        }
        EnsureOrderHoldsExactlyTheAcceptedPlayers(playerOrder);
        if (!HasAccepted(traitorId))
        {
            throw new DomainException("The traitor must be one of the players who accepted the offer.");
        }
        if (points.Select(point => point.QuizId).Distinct().Count() != points.Count)
        {
            throw new DomainException("A quiz can be only one point of a Traitor game.");
        }
    }

    private void EnsureOrderHoldsExactlyTheAcceptedPlayers(IReadOnlyList<Guid> playerOrder)
    {
        var holdsEachOnce = playerOrder.Distinct().Count() == playerOrder.Count;
        if (!holdsEachOnce
            || playerOrder.Count != CountPlayers(TraitorGameResponse.Accepted)
            || !playerOrder.All(HasAccepted))
        {
            throw new DomainException("The order of a Traitor game must hold exactly the players who accepted the offer.");
        }
    }

    private void EnsureOfferIsOpenAt(DateTime now)
    {
        if (Status != TraitorGameStatus.Offered || now >= OfferEndsAt)
        {
            throw new DomainException("This Traitor game offer is closed.");
        }
    }

    private TraitorGamePlayer GetPlayerInTaskPhase(Guid playerId, DateTime now)
    {
        if (!IsInTaskPhase(now))
        {
            throw new DomainException("This Traitor game is not in its task phase.");
        }
        EnsureIsPlaying(playerId);
        return GetPlayer(playerId);
    }

    // A lock on a point stops everyone, the traitor too, from opening and answering the task there.
    private void EnsurePointIsNotLocked(Guid quizId, DateTime now)
    {
        var activeLock = ActiveLock(quizId, now);
        if (activeLock is not null)
        {
            throw new DomainException($"This point is locked until {activeLock.EndsAt:HH:mm:ss} UTC.");
        }
    }

    private IEnumerable<TraitorPointLock> LocksStartedInTaskPhase()
    {
        return _pointLocks.Where(pointLock => pointLock.StartsAt < TaskPhaseEnd());
    }

    // The task phase ends with the last answer when everyone who plays has answered all of their tasks, and otherwise
    // at its planned end. The time does not depend on when a check comes.
    private DateTime? TaskPhaseEnd()
    {
        var everyoneAnswered = AcceptedPlayers().All(player => player.HasAnsweredAllTasks());
        return everyoneAnswered ? LastTaskAnsweredAt : TasksEndAt;
    }

    private IEnumerable<TraitorGamePlayer> AcceptedPlayers()
    {
        return _players.Where(player => player.Response == TraitorGameResponse.Accepted);
    }

    private TraitorGamePlayer GetPlayer(Guid playerId)
    {
        var player = _players.FirstOrDefault(candidate => candidate.PlayerId == playerId);
        if (player is null)
        {
            throw new DomainException("You are not in this Traitor game offer.");
        }
        return player;
    }

    private int CountPlayers(TraitorGameResponse response)
    {
        return _players.Count(player => player.Response == response);
    }

    private void Fail(TraitorGameFailureReason reason)
    {
        Status = TraitorGameStatus.Failed;
        FailureReason = reason;
    }
}
