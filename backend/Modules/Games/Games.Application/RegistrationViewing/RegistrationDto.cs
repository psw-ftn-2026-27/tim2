using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;

namespace Games.Application.RegistrationViewing;

// HasTooFewMembers tells that fewer participants are still members than MinimumTeamSize. It is always false for a
// registration that is no longer active. IsOwner tells that the user who asks owns the club. Challenges are in the
// order of their numbers.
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
    bool IsOwner,
    List<RegistrationParticipantDto> Participants,
    List<PlayerPeakChallengeDto> Challenges);
