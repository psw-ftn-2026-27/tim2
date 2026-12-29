namespace Games.Application.ClubRegistration;

// HasTooFewMembers tells that fewer participants are still members than MinimumTeamSize. It is always false for a
// registration that is no longer active.
public sealed record RegistrationDto(
    Guid Id,
    string ConquestName,
    string ClubName,
    bool IsActive,
    int MinimumTeamSize,
    bool HasTooFewMembers,
    List<RegistrationParticipantDto> Participants);
