using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;

namespace Games.Application.ClubRegistration;

// HasTooFewMembers tells that fewer participants are still members than MinimumTeamSize. It is always false for a
// registration that is no longer active.
public sealed record RegistrationDto(
    Guid Id,
    Guid ConquestId,
    string ConquestName,
    PeakConquestStatus ConquestStatus,
    string ClubName,
    PeakConquestRegistrationState State,
    DateTime RegisteredAt,
    int MinimumTeamSize,
    bool HasTooFewMembers,
    List<RegistrationParticipantDto> Participants);
