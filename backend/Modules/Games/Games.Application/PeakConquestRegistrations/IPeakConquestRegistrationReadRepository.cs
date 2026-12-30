using Games.Application.RegistrationViewing;
using Shared.Domain;

namespace Games.Application.PeakConquestRegistrations;

public interface IPeakConquestRegistrationReadRepository
{
    // The registrations of clubIds that the user may see: all of those of ownedClubIds, and of the other clubs only the
    // ones the user was chosen for. The same rule as PeakConquestRegistration.EnsureVisibleTo, so change them together.
    // ownedClubIds is always a subset of clubIds, because Social counts the owner among the members of a club.
    Task<PageResult<StoredRegistrationDto>> GetVisibleToAsync(Guid userId, List<Guid> clubIds, List<Guid> ownedClubIds, int page, int pageSize);

    Task<StoredRegistrationDto?> GetByIdAsync(Guid id);

    // The challenges of the conquest whose XP the user already got, in any registration of any club.
    Task<List<Guid>> GetAwardedChallengeIdsAsync(Guid userId, Guid conquestId);

    // The badges of the club, the newest first. A retired or archived conquest counts too.
    Task<List<ClubBadgeDto>> GetClubBadgesAsync(Guid clubId);
}
