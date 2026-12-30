using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The offer of a Traitor game and the game itself: the players, their answers and the deadlines stay the same
// from the offer to the end of the game.
public sealed class TraitorGame : AggregateRoot
{
    public const int MinimumPlayers = 4;
    public const int MinimumPoints = 4;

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
    // Recording who was in range at the start of a lock changes only the lock's row, so without this two simultaneous
    // checks could both record it, and the second would replace the first.
    public DateTime? LastLockStartRecordedAt { get; private set; }
    // Leaving too changes only a player's row, so without this a player could leave while someone votes for them.
    public DateTime? LastLeftAt { get; private set; }
    // When the traitor left or their allowed absence ran out, not the time of the check that noticed it.
    public DateTime? CancelledAt { get; private set; }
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
        FailIfCannotStart(now);
    }

    public bool IsReadyToStart(DateTime now)
    {
        return Status == TraitorGameStatus.Offered && Offer().IsReadyToStart(now);
    }

    // Any state other than an open or ended offer stays as it is.
    public void FailIfCannotStart(DateTime now)
    {
        if (Status == TraitorGameStatus.Offered && Offer().FailureReasonAt(now) is { } reason)
        {
            Fail(reason);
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
        RecordPresence(traitorId, now);
    }

    // An offer is active for a player who accepted it until a minute after its end, and a started game until its
    // voting ends, even when no check has moved it to the voting or finished it yet. A finished, failed or cancelled
    // game is not, nor is a started game for a player who left it.
    public bool IsActiveFor(Guid playerId, DateTime now)
    {
        return Status == TraitorGameStatus.Offered
            ? Offer().IsActiveAt(now)
            : IsBeingPlayed(now) && IsPlaying(playerId);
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
    // point is one of the traitor's own tasks, so the traitor may lock any point of the game. A player who left before
    // is not recorded: they no longer play, and their saved position does not tell where they are.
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
        var refusal = Locks().LockRefusalReason(quizId, now);
        if (refusal is not null)
        {
            throw new DomainException(TraitorLockRefusalMessage.For(refusal.Value));
        }

        var recordedIds = playersInRangeIds.Where(IsPlaying).ToList();
        _pointLocks.Add(new TraitorPointLock(quizId, recordedIds, Settings.LockDelay, Settings.LockDuration, now));
        LastPointLockedAt = now;
    }

    // The points whose lock started, but nobody has recorded yet who was in range then.
    public IReadOnlyList<Guid> PointsAwaitingStartRecord(DateTime now)
    {
        return Status is TraitorGameStatus.InProgress or TraitorGameStatus.Voting
            ? Locks().AwaitingStartRecord(now).Select(pointLock => pointLock.QuizId).ToList()
            : [];
    }

    // Called only by TraitorPointLocker. The first record stays, so it is safe to repeat.
    public void RecordPlayersAtLockStart(Guid quizId, IReadOnlyList<Guid> playersInRangeIds, DateTime now)
    {
        if (!PointsAwaitingStartRecord(now).Contains(quizId))
        {
            return;
        }

        var index = _pointLocks.FindIndex(pointLock => pointLock.QuizId == quizId && pointLock.IsActive(now));
        _pointLocks[index] = _pointLocks[index].WithPlayersInRangeAtStart(playersInRangeIds.Where(IsPlaying).ToList());
        LastLockStartRecordedAt = now;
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

    // Made anew on every call: a lock or an answer changes the locks and the end of the task phase, so a copy kept
    // from before such a change would answer from the old state.
    public TraitorGameLocks Locks()
    {
        return new TraitorGameLocks(_pointLocks, Settings, TaskPhaseEnd());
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

    // A player of any role leaves only before they vote, and nobody comes back. Without the traitor the game makes no
    // sense, so their leaving cancels it; without anyone else it goes on.
    public void Leave(Guid playerId, DateTime now)
    {
        if (!IsBeingPlayed(now))
        {
            throw new DomainException("This Traitor game is not in progress.");
        }
        EnsureIsPlaying(playerId);
        var player = GetPlayer(playerId);
        player.EnsureCanLeave();

        if (playerId == TraitorId)
        {
            Cancel(now);
            return;
        }
        player.Leave(now);
        LastLeftAt = now;
    }

    // Goes first in every command of a started game, before the traitor's presence is recorded, so a traitor who comes
    // back too late does not erase their own absence. Returns whether the game is cancelled, now or before.
    public bool CancelIfTraitorGone(DateTime now)
    {
        var absenceEnd = TraitorAbsenceEnd();
        if (now > absenceEnd && absenceEnd < VotingEnd())
        {
            Cancel(absenceEnd.Value);
        }
        return Status == TraitorGameStatus.Cancelled;
    }

    // Only the traitor's presence is recorded, because only their absence cancels the game. It changes only the
    // player's row on purpose: a change of the game's row every 10 seconds would make the other players' requests fail.
    public void RecordPresence(Guid playerId, DateTime now)
    {
        if (playerId == TraitorId)
        {
            GetPlayer(playerId).RecordPresence(now);
        }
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
        if (!IsPlaying(votedForPlayerId))
        {
            throw new DomainException("You can vote only for a player who is in this Traitor game.");
        }

        GetPlayer(playerId).CastVote(votedForPlayerId);
        LastVotedAt = now;
    }

    // Like the start of the voting, it is safe to repeat.
    public void FinishVotingIfDue(DateTime now)
    {
        if (Status == TraitorGameStatus.Voting && now >= VotingEnd())
        {
            Status = TraitorGameStatus.Finished;
        }
    }

    // Empty until the game is finished, so the outcome cannot leak while the voting lasts. The players who left are part
    // of it: their tasks stay the team's tasks, and they count as players who abstained.
    public TraitorGameOutcome? Outcome()
    {
        return Status == TraitorGameStatus.Finished
            ? new TraitorGameOutcome(AcceptedPlayers().ToList(), TraitorId!.Value, Locks().StartedInTaskPhase())
            : null;
    }

    // Stricter than EnsureIsInOffer, which also lets in a player who declined the offer, did not answer it or left.
    public void EnsureIsPlaying(Guid playerId)
    {
        if (!IsPlaying(playerId))
        {
            throw new DomainException("You are not playing this Traitor game.");
        }
    }

    // Only a player of the offer may check it, whatever their answer.
    public void EnsureIsInOffer(Guid playerId)
    {
        GetPlayer(playerId);
    }

    // Whether the player accepted the offer and has not left the game.
    public bool IsPlaying(Guid playerId)
    {
        return PlayersInGame().Any(player => player.PlayerId == playerId);
    }

    // Whether the player accepted the offer, also when they left the game later.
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
        Offer().EnsureOrderAndTraitorAccepted(playerOrder, traitorId);
        if (points.Select(point => point.QuizId).Distinct().Count() != points.Count)
        {
            throw new DomainException("A quiz can be only one point of a Traitor game.");
        }
    }

    private void EnsureOfferIsOpenAt(DateTime now)
    {
        if (Status != TraitorGameStatus.Offered || !Offer().IsOpenAt(now))
        {
            throw new DomainException("This Traitor game offer is closed.");
        }
    }

    private TraitorGameOffer Offer()
    {
        return new TraitorGameOffer(_players, OfferEndsAt);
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
        if (Locks().ActiveLock(quizId, now) is not null)
        {
            throw new DomainException("This point is locked now.");
        }
    }

    // The task phase ends once everyone still in the game has answered all of their tasks, with the last answer or the
    // last leaving, and otherwise at its planned end. The time does not depend on when a check comes, and it no longer
    // changes once the voting has started, so a player who leaves later does not move it.
    private DateTime? TaskPhaseEnd()
    {
        if (VotingStartedAt is not null)
        {
            return VotingStartedAt;
        }

        var everyoneAnswered = PlayersInGame().All(player => player.HasAnsweredAllTasks());
        return everyoneAnswered ? Later(LastTaskAnsweredAt, LastLeftAt) : TasksEndAt;
    }

    // The voting ends once everyone still in the game has voted, with the last vote or the last leaving, and at its
    // planned end at the latest. Before the voting starts, the planned end follows from the end of the task phase.
    private DateTime? VotingEnd()
    {
        var plannedEnd = TaskPhaseEnd() + Settings.VotingDuration;
        var everyoneVoted = PlayersInGame().All(player => player.Vote is not null);
        var lastChange = Later(LastVotedAt, LastLeftAt);
        return everyoneVoted && lastChange < plannedEnd ? lastChange : plannedEnd;
    }

    // When the traitor counts as gone. Empty when their absence does not matter, because they voted or the game is not
    // being played, and in a game started before the presence was recorded, until the traitor's first check.
    private DateTime? TraitorAbsenceEnd()
    {
        if (Status is not (TraitorGameStatus.InProgress or TraitorGameStatus.Voting))
        {
            return null;
        }

        var traitor = GetPlayer(TraitorId!.Value);
        return traitor.Vote is null ? traitor.LastSeenAt + Settings.TraitorAbsenceLimit : null;
    }

    private bool IsBeingPlayed(DateTime now)
    {
        return Status is (TraitorGameStatus.InProgress or TraitorGameStatus.Voting) && now < VotingEnd();
    }

    private static DateTime? Later(DateTime? first, DateTime? second)
    {
        return second is null || first > second ? first : second;
    }

    private IEnumerable<TraitorGamePlayer> PlayersInGame()
    {
        return AcceptedPlayers().Where(player => player.LeftAt is null);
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

    private void Cancel(DateTime cancelledAt)
    {
        Status = TraitorGameStatus.Cancelled;
        CancelledAt = cancelledAt;
    }

    private void Fail(TraitorGameFailureReason reason)
    {
        Status = TraitorGameStatus.Failed;
        FailureReason = reason;
    }
}
