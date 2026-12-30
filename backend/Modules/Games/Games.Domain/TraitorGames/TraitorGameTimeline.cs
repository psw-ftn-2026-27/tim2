namespace Games.Domain.TraitorGames;

// The deadlines of a started game: the end of the task phase, of the voting and of the traitor's allowed absence.
// Everything is calculated from the game's current state and nothing is stored or changed here; TraitorGame changes
// the state. Made anew on every call, because an answer, a vote or a leaving moves the deadlines.
internal sealed class TraitorGameTimeline
{
    private readonly TraitorGame _game;

    internal TraitorGameTimeline(TraitorGame game)
    {
        _game = game;
    }

    // The task phase ends once everyone still in the game has answered all of their tasks, with the last answer or the
    // last leaving, and otherwise at its planned end. The time does not depend on when a check comes, and it no longer
    // changes once the voting has started, so a player who leaves later does not move it.
    internal DateTime? TaskPhaseEnd()
    {
        if (_game.VotingStartedAt is not null)
        {
            return _game.VotingStartedAt;
        }

        var everyoneAnswered = _game.PlayersInGame().All(player => player.HasAnsweredAllTasks());
        return everyoneAnswered ? Later(_game.LastTaskAnsweredAt, _game.LastLeftAt) : _game.TasksEndAt;
    }

    // The planned end of the voting; empty until the voting starts.
    internal DateTime? VotingEndsAt()
    {
        return _game.VotingStartedAt + _game.Settings.VotingDuration;
    }

    // The voting ends once everyone still in the game has voted, with the last vote or the last leaving, and at its
    // planned end at the latest. Before the voting starts, the planned end follows from the end of the task phase.
    internal DateTime? VotingEnd()
    {
        var plannedEnd = TaskPhaseEnd() + _game.Settings.VotingDuration;
        var everyoneVoted = _game.PlayersInGame().All(player => player.Vote is not null);
        var lastChange = Later(_game.LastVotedAt, _game.LastLeftAt);
        return everyoneVoted && lastChange < plannedEnd ? lastChange : plannedEnd;
    }

    internal bool IsBeingPlayed(DateTime now)
    {
        return _game.Status is (TraitorGameStatus.InProgress or TraitorGameStatus.Voting) && now < VotingEnd();
    }

    // When the traitor's absence cancels the game. Empty when it does not: the traitor voted, the game is not being
    // played, it was started before the presence was recorded and the traitor has not checked yet, or the absence
    // runs out only after the voting has ended.
    internal DateTime? TraitorGoneAt()
    {
        var absenceEnd = TraitorAbsenceEnd();
        return absenceEnd < VotingEnd() ? absenceEnd : null;
    }

    // A comparison with an empty time is false, so a game without such a time is never gone.
    internal bool IsTraitorGoneAt(DateTime now)
    {
        return now > TraitorGoneAt();
    }

    private DateTime? TraitorAbsenceEnd()
    {
        if (_game.Status is not (TraitorGameStatus.InProgress or TraitorGameStatus.Voting))
        {
            return null;
        }

        var traitor = _game.Players.Single(player => player.PlayerId == _game.TraitorId);
        return traitor.Vote is null ? traitor.LastSeenAt + _game.Settings.TraitorAbsenceLimit : null;
    }

    private static DateTime? Later(DateTime? first, DateTime? second)
    {
        return second is null || first > second ? first : second;
    }
}
