using Games.Domain.PeakConquests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

// A club registered for a peak conquest, with the members chosen to take part.
public sealed class PeakConquestRegistration : AggregateRoot
{
    public Guid ConquestId { get; private set; }
    public Guid ClubId { get; private set; }
    public List<Guid> ParticipantIds { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public PeakConquestRegistrationStatus Status { get; private set; }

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
    public void Withdraw(PeakConquestStatus conquestStatus, PeakConquestStatus lastSeenConquestStatus)
    {
        if (!IsActive(conquestStatus))
        {
            throw new DomainException("Only an active registration can be withdrawn.");
        }
        if (lastSeenConquestStatus != conquestStatus)
        {
            throw new DomainException("The peak conquest was retired since you loaded the registration. If you withdraw now, the club cannot register for it again.");
        }

        Status = PeakConquestRegistrationStatus.Withdrawn;
    }

    // Takes the status of the conquest, because archiving a conquest ends its registrations without changing them.
    // Status alone therefore does not say whether the registration still lasts. A withdrawn registration stays
    // withdrawn when the conquest is archived later.
    public PeakConquestRegistrationState StateFor(PeakConquestStatus conquestStatus)
    {
        if (Status == PeakConquestRegistrationStatus.Withdrawn)
        {
            return PeakConquestRegistrationState.Withdrawn;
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
}
