using Games.Application.PeakConquestRegistrations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;

namespace Games.Application.RegistrationViewing;

// HasTooFewMembers tells that fewer participants are still members than MinimumTeamSize. It is always false for a
// registration that is no longer active. IsOwner tells that the user who asks owns the club, and IsParticipant that they
// were chosen for the registration. CompletedAt and Badge are null until the last challenge is solved. CurrentAttempt is
// null while nobody tries to solve the current challenge. Challenges are in the order of their numbers.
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
    bool IsParticipant,
    int SolvedChallengeCount,
    DateTime? CompletedAt,
    ClubBadgeDto? Badge,
    RegistrationAttemptDto? CurrentAttempt,
    List<RegistrationParticipantDto> Participants,
    List<RegistrationChallengeDto> Challenges);
