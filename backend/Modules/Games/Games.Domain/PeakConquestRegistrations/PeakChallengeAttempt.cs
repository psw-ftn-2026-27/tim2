using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

// One try of the club to solve a challenge of the conquest, from the first player who joins until the time window ends.
// It changes only through its registration. A solved attempt stays and is the progress of the club.
public sealed class PeakChallengeAttempt : Entity
{
    private readonly List<PeakChallengeParticipant> _participants = [];

    public Guid ChallengeId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime? SolvedAt { get; private set; }
    public IReadOnlyList<PeakChallengeParticipant> Participants => _participants;

    private PeakChallengeAttempt() { }

    internal PeakChallengeAttempt(Guid challengeId, DateTime startedAt, DateTime endsAt)
        : base(Guid.NewGuid())
    {
        ChallengeId = challengeId;
        StartedAt = startedAt;
        EndsAt = endsAt;
    }

    public bool HasParticipant(Guid playerId)
    {
        return _participants.Any(participant => participant.PlayerId == playerId);
    }

    public bool IsInProgressAt(DateTime now)
    {
        return SolvedAt is null && now < EndsAt;
    }

    internal List<Guid> PresentPlayers(ClubRoster roster, DateTime now)
    {
        return _participants
            .Where(participant => participant.IsPresent(roster, now))
            .Select(participant => participant.PlayerId)
            .ToList();
    }

    internal void Join(Guid playerId, DateTime now)
    {
        if (HasParticipant(playerId))
        {
            throw new DomainException("You have already joined this challenge.");
        }

        _participants.Add(new PeakChallengeParticipant(playerId, now));
    }

    internal void RecordCheck(Guid playerId, DateTime now)
    {
        _participants.Single(participant => participant.PlayerId == playerId).RecordCheck(now);
    }

    internal void Remove(Guid playerId)
    {
        _participants.RemoveAll(participant => participant.PlayerId == playerId);
    }

    // Returns true when someone was removed.
    internal bool RemoveAbsent(ClubRoster roster, DateTime now)
    {
        return _participants.RemoveAll(participant => !participant.IsPresent(roster, now)) > 0;
    }

    // Does nothing and returns false while there are not enough participants. A player who already got the XP of this
    // challenge counts like everyone else, but does not get it again.
    internal bool Solve(int requiredParticipants, int xp, IReadOnlyList<Guid> awardedPlayerIds, DateTime now)
    {
        if (_participants.Count < requiredParticipants)
        {
            return false;
        }

        SolvedAt = now;
        foreach (var participant in _participants.Where(participant => !awardedPlayerIds.Contains(participant.PlayerId)))
        {
            participant.EarnXp(xp);
        }
        return true;
    }
}
