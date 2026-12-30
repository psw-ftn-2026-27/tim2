using Games.Application.PeakConquestRegistrations;

namespace Games.Application.ClubRegistration;

// Members include the owner. ActiveRegistrationId is null while the club is not registered for the conquest, and also
// when HasCompletedConquest is true, since such a club cannot register again. MissingBadges is null when the club has
// enough badges for the difficulty of the conquest.
public sealed record ClubForRegistrationDto(
    List<ClubMemberDto> Members,
    Guid? ActiveRegistrationId,
    bool HasCompletedConquest,
    MissingBadgesDto? MissingBadges);
