using Games.Domain.PeakConquests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

// A club registered for a peak conquest, with the members chosen to take part.
public sealed class PeakConquestRegistration : AggregateRoot
{
    private readonly List<PeakChallengeAttempt> _attempts = [];

    public Guid ConquestId { get; private set; }
    public Guid ClubId { get; private set; }
    public List<Guid> ParticipantIds { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public PeakConquestRegistrationStatus Status { get; private set; }
    // When the last challenge was solved. A completed registration is the club's badge for the conquest, so this is also
    // when the badge was awarded.
    public DateTime? CompletedAt { get; private set; }
    // The attempts and their participants have their own tables, so everyone who joins, everyone who is removed and every
    // solution also changes this. Without it the registration's row would stay the same, and its concurrency token would
    // miss, for example, a check that removes a player while another one gives that player XP. A check that removes nobody
    // leaves it alone, so the checks of different players do not turn each other away.
    public DateTime? LastChangedAt { get; private set; }
    // The solved attempts are the progress of the club. At most one attempt is not solved.
    public IReadOnlyList<PeakChallengeAttempt> Attempts => _attempts;

    private PeakConquestRegistration()
    {
        ParticipantIds = null!;
    }

    public PeakConquestRegistration(Guid conquestId, Guid clubId, IReadOnlyList<Guid> participantIds, DateTime now)
        : base(Guid.NewGuid())
    {
        if (participantIds.Distinct().Count() != participantIds.Count)
        {
            throw new DomainException("Each member can be in a registration only once.");
        }

        ConquestId = conquestId;
        ClubId = clubId;
        ParticipantIds = [.. participantIds];
        RegisteredAt = now;
        Status = PeakConquestRegistrationStatus.Active;
    }

    // lastSeenConquestStatus is the status of the conquest the owner saw. If it differs, the conquest was retired since
    // then, and the owner would withdraw without knowing that the club cannot register for it again.
    // lastSeenSolvedChallengeCount is the progress the owner saw, all of which the club loses by withdrawing.
    public void Withdraw(PeakConquestStatus conquestStatus, PeakConquestStatus lastSeenConquestStatus, int lastSeenSolvedChallengeCount)
    {
        if (!IsActive(conquestStatus))
        {
            throw new DomainException("Only an active registration can be withdrawn.");
        }
        if (lastSeenConquestStatus != conquestStatus)
        {
            throw new DomainException("The peak conquest was retired since you loaded the registration. If you withdraw now, the club cannot register for it again.");
        }
        if (lastSeenSolvedChallengeCount != SolvedChallengeCount())
        {
            throw new DomainException("The team solved another challenge since you loaded the registration. Check the new progress before you withdraw.");
        }

        Status = PeakConquestRegistrationStatus.Withdrawn;
    }

    // Takes the status of the conquest, because archiving a conquest ends its registrations without changing them.
    // Status alone therefore does not say whether the registration still lasts. A withdrawn or completed registration
    // stays as it is when the conquest is archived later.
    public PeakConquestRegistrationState StateFor(PeakConquestStatus conquestStatus)
    {
        if (Status == PeakConquestRegistrationStatus.Withdrawn)
        {
            return PeakConquestRegistrationState.Withdrawn;
        }
        if (Status == PeakConquestRegistrationStatus.Completed)
        {
            return PeakConquestRegistrationState.Completed;
        }
        if (conquestStatus == PeakConquestStatus.Archived)
        {
            return PeakConquestRegistrationState.Archived;
        }
        return PeakConquestRegistrationState.Active;
    }

    public bool IsActive(PeakConquestStatus conquestStatus)
    {
        return StateFor(conquestStatus) == PeakConquestRegistrationState.Active;
    }

    // The participants who are still members of the club. One who left stays in the registration and counts again
    // after coming back.
    public List<Guid> CurrentParticipants(ClubRoster roster)
    {
        return ParticipantIds.Where(roster.HasMember).ToList();
    }

    // Only the owner of the club and the participants who are still its members may see the registration. Everyone else
    // gets the same answer as for a missing one.
    public void EnsureVisibleTo(ClubRoster roster, Guid userId)
    {
        if (!roster.IsOwnedBy(userId) && !CurrentParticipants(roster).Contains(userId))
        {
            throw new NotFoundException($"Registration {Id} does not exist.");
        }
    }

    public int SolvedChallengeCount()
    {
        return _attempts.Count(attempt => attempt.SolvedAt is not null);
    }

    // The challenge the club has to solve now, the first unsolved one by number, or null when all of them are solved.
    public PeakChallenge? CurrentChallenge(PeakConquest conquest)
    {
        return conquest.Challenges.FirstOrDefault(challenge => SolvedAttempt(challenge.Id) is null);
    }

    public PeakChallengeAttempt? SolvedAttempt(Guid challengeId)
    {
        return _attempts.FirstOrDefault(attempt => attempt.ChallengeId == challengeId && attempt.SolvedAt is not null);
    }

    // An attempt whose time window has ended is no longer in progress, even though it stays stored until the next one.
    public PeakChallengeAttempt? AttemptInProgress(DateTime now)
    {
        return _attempts.FirstOrDefault(attempt => attempt.IsInProgressAt(now));
    }

    // The players who count at this moment. Those who left the club or stopped checking are left out even before a check
    // removes them. Empty when no attempt is in progress.
    public List<Guid> JoinedPlayers(ClubRoster roster, DateTime now)
    {
        return AttemptInProgress(now)?.PresentPlayers(roster, now) ?? [];
    }

    // The methods below are called only by PeakChallengeSolver, which checks the rules that need more than the registration.

    // Starts an attempt or joins the one in progress. An attempt whose window ended unsolved is replaced by the new one.
    internal void Join(Guid challengeId, Guid playerId, DateTime endsAt, DateTime now)
    {
        var attempt = AttemptInProgress(now);
        if (attempt is null)
        {
            _attempts.RemoveAll(ended => ended.SolvedAt is null);
            attempt = new PeakChallengeAttempt(challengeId, now, endsAt);
            _attempts.Add(attempt);
        }

        attempt.Join(playerId, now);
        LastChangedAt = now;
    }

    internal void RemoveFromAttempt(Guid playerId, DateTime now)
    {
        AttemptInProgress(now)?.Remove(playerId);
        LastChangedAt = now;
    }

    // Removes those who left the club and those without a check for too long.
    internal void RemoveAbsent(ClubRoster roster, DateTime now)
    {
        if (AttemptInProgress(now)?.RemoveAbsent(roster, now) == true)
        {
            LastChangedAt = now;
        }
    }

    // Returns true only when this call solved the challenge. Solving the last one completes the registration.
    // The solution is also recorded on the conquest, see PeakConquest.LastSolvedAt.
    internal bool SolveCurrentChallenge(PeakConquest conquest, IReadOnlyList<Guid> awardedPlayerIds, DateTime now)
    {
        var content = CurrentChallenge(conquest)?.Content;
        var attempt = AttemptInProgress(now);
        if (content is null || attempt is null || !attempt.Solve(content.RequiredParticipants, content.Xp, awardedPlayerIds, now))
        {
            return false;
        }

        LastChangedAt = now;
        conquest.RecordSolution(now);
        if (CurrentChallenge(conquest) is null)
        {
            Status = PeakConquestRegistrationStatus.Completed;
            CompletedAt = now;
        }
        return true;
    }
}
