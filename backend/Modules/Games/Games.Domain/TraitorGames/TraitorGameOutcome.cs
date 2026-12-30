namespace Games.Domain.TraitorGames;

// How a finished game ended. The votes and the answers no longer change then, so everything is calculated from
// them and nothing is stored. Only TraitorGame.Outcome creates it, so there is no outcome while the voting lasts.
public sealed class TraitorGameOutcome
{
    private readonly IReadOnlyList<TraitorGamePlayer> _players;
    private readonly Guid _traitorId;
    private readonly IReadOnlyList<TraitorPointLock> _startedLocks;

    // Takes only the players who accepted the offer and only the locks that started in the task phase.
    internal TraitorGameOutcome(IReadOnlyList<TraitorGamePlayer> players, Guid traitorId, IReadOnlyList<TraitorPointLock> startedLocks)
    {
        _players = players;
        _traitorId = traitorId;
        _startedLocks = startedLocks;
    }

    // The traitor needs strictly more votes than every other player, so a tie and a voting without votes do not
    // find them. A player who abstained counts for nobody.
    public bool IsTraitorFound()
    {
        var votesForTraitor = CountVotesFor(_traitorId);
        return _players
            .Where(player => player.PlayerId != _traitorId)
            .All(player => CountVotesFor(player.PlayerId) < votesForTraitor);
    }

    public int TeamTaskCount()
    {
        return TeamTasks().Count();
    }

    public int SolvedTeamTaskCount()
    {
        return TeamTasks().Count(task => task.Answer is { IsCorrect: true });
    }

    // At least half of the team's tasks, which is one per player, since every player has two.
    public bool HasTeamSolvedEnough()
    {
        return SolvedTeamTaskCount() * 2 >= TeamTaskCount();
    }

    public TraitorGameWinner Winner()
    {
        return IsTraitorFound() && HasTeamSolvedEnough() ? TraitorGameWinner.Team : TraitorGameWinner.Traitor;
    }

    public int PlayerCount()
    {
        return _players.Count;
    }

    // A fraction from 0 to 1. The team always has tasks, since a game has at least four players.
    public double SolvedTeamTaskRate()
    {
        return (double)SolvedTeamTaskCount() / TeamTaskCount();
    }

    // A fraction from 0 to 1 of the votes that were cast, so a player who abstained does not lower it. Empty when
    // nobody voted, never 0.
    public double? TraitorVoteRate()
    {
        var castVoteCount = _players.Count(player => player.Vote is not null);
        return castVoteCount == 0 ? null : (double)CountVotesFor(_traitorId) / castVoteCount;
    }

    public int StartedLockCount()
    {
        return _startedLocks.Count;
    }

    // Counted from the players recorded at the activation of each lock.
    public int LocksWithOnlyTraitorInRangeCount()
    {
        return _startedLocks.Count(pointLock => pointLock.OnlyTraitorInRange(_traitorId));
    }

    // The traitor's answers are recorded like everyone else's, but they are not the team's progress.
    private IEnumerable<TraitorTask> TeamTasks()
    {
        return _players.Where(player => player.PlayerId != _traitorId).SelectMany(player => player.Tasks);
    }

    private int CountVotesFor(Guid playerId)
    {
        return _players.Count(player => player.Vote?.VotedForPlayerId == playerId);
    }
}
