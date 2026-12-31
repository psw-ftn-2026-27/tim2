using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

// The rules of a registration that need the conquest, the club and its registrations together.
public sealed class PeakConquestRegistrar
{
    // currentRegistration is the active or completed registration of the club for this conquest, or null when it has none.
    public PeakConquestRegistration Register(
        PeakConquest conquest,
        ClubRoster roster,
        ClubBadges badges,
        PeakConquestRegistration? currentRegistration,
        IReadOnlyList<Guid> participantIds,
        DateTime now)
    {
        if (conquest.Status != PeakConquestStatus.Published)
        {
            throw new DomainException("A club can register only for a published peak conquest.");
        }
        if (currentRegistration?.Status == PeakConquestRegistrationStatus.Completed)
        {
            throw new DomainException("This club has already completed this peak conquest.");
        }
        if (currentRegistration is not null)
        {
            throw new DomainException("This club is already registered for this peak conquest.");
        }
        EnsureHasBadges(conquest, badges);
        if (!participantIds.All(roster.HasMember))
        {
            throw new DomainException("Every participant must be a member of the club.");
        }
        var minimumTeamSize = conquest.MinimumTeamSize();
        if (participantIds.Count < minimumTeamSize)
        {
            throw new DomainException($"This peak conquest needs at least {minimumTeamSize} participants.");
        }

        return new PeakConquestRegistration(conquest.Id, roster.ClubId, participantIds, now);
    }

    private static void EnsureHasBadges(PeakConquest conquest, ClubBadges badges)
    {
        var missing = badges.MissingFor(conquest.Difficulty);
        if (missing is not null)
        {
            var difficulty = missing.Difficulty.ToString().ToLowerInvariant();
            throw new DomainException(
                $"The club cannot register yet. Badges it still needs from different {difficulty} peak conquests: {missing.Count}.");
        }
    }
}
