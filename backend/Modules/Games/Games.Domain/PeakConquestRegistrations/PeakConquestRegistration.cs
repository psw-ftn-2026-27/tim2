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

    // Takes the status of the conquest, because archiving a conquest ends its registrations without changing them.
    // Status alone therefore does not say whether the registration still lasts.
    public bool IsActive(PeakConquestStatus conquestStatus)
    {
        return Status == PeakConquestRegistrationStatus.Active && conquestStatus != PeakConquestStatus.Archived;
    }

    // The participants who are still members of the club. One who left stays in the registration and counts again
    // after coming back.
    public List<Guid> CurrentParticipants(ClubRoster roster)
    {
        return ParticipantIds.Where(roster.HasMember).ToList();
    }
}
