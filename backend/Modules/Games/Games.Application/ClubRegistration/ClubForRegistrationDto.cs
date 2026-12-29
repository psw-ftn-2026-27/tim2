namespace Games.Application.ClubRegistration;

// Members include the owner. ActiveRegistrationId is null while the club is not registered for the conquest,
// and MissingBadges is null when the club has enough badges for its difficulty.
public sealed record ClubForRegistrationDto(
    List<ClubMemberDto> Members,
    Guid? ActiveRegistrationId,
    MissingBadgesDto? MissingBadges);
