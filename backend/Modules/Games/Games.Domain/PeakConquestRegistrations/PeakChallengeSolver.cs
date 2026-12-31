using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

// The rules of solving that need the conquest, the registration, the club and the player's position together.
public sealed class PeakChallengeSolver
{
    // The players who are no longer there are removed first, so one whose check came too late can join again at once.
    public void Join(
        PeakConquest conquest,
        PeakConquestRegistration registration,
        Guid challengeId,
        ClubRoster roster,
        Guid playerId,
        Location position,
        DateTime now)
    {
        registration.RemoveAbsent(roster, now);
        EnsureIsActive(conquest, registration);
        if (!registration.CurrentParticipants(roster).Contains(playerId))
        {
            throw new DomainException("Only the chosen participants who are still members of the club can join a challenge.");
        }
        var challenge = registration.CurrentChallenge(conquest);
        if (challenge is null || challenge.Id != challengeId)
        {
            throw new DomainException("This is not the challenge your club has to solve now.");
        }
        if (!challenge.Content.IsWithinRange(position))
        {
            throw new DomainException("You are outside the challenge range. Come closer to join it.");
        }
        if (!challenge.Content.IsOpenAt(now))
        {
            throw new DomainException("The challenge time window is not open now.");
        }

        registration.Join(challengeId, playerId, challenge.Content.Window.EndAfter(now), now);
    }

    // Returns the participants to tell that the challenge was solved: when this check solves it, everyone in the attempt
    // at that moment, the player who checked included; otherwise no one.
    // awardedPlayerIds are the players who already got the XP of this challenge, in any registration.
    public IReadOnlyList<PeakChallengeParticipant> Check(
        PeakConquest conquest,
        PeakConquestRegistration registration,
        Guid challengeId,
        ClubRoster roster,
        IReadOnlyList<Guid> awardedPlayerIds,
        Guid playerId,
        Location? position,
        DateTime now)
    {
        // Comes before the state of the registration: another player's check may have just solved the last challenge
        // and completed the registration, and that is not an error for the rest of the team.
        if (registration.SolvedAttempt(challengeId)?.HasParticipant(playerId) == true)
        {
            return [];
        }
        EnsureIsActive(conquest, registration);
        // Another player's check may have removed this player, so not being in the attempt is not an error either.
        var attempt = registration.AttemptInProgress(now);
        if (attempt is null || attempt.ChallengeId != challengeId || !attempt.HasParticipant(playerId))
        {
            return [];
        }

        // The check is recorded before the inactive are removed, so a player whose check is late does not remove themselves.
        var challenge = registration.CurrentChallenge(conquest)!;
        if (position is not null && challenge.Content.IsWithinRange(position))
        {
            attempt.RecordCheck(playerId, now);
        }
        else
        {
            registration.RemoveFromAttempt(playerId, now);
        }
        registration.RemoveAbsent(roster, now);

        return registration.SolveCurrentChallenge(conquest, awardedPlayerIds, now) ? attempt.Participants : [];
    }

    private static void EnsureIsActive(PeakConquest conquest, PeakConquestRegistration registration)
    {
        if (!registration.IsActive(conquest.Status))
        {
            throw new DomainException("Challenges can be solved only in an active registration.");
        }
    }
}
