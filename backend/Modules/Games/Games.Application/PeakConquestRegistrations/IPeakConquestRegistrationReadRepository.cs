using Games.Application.RegistrationViewing;
using Shared.Domain;

namespace Games.Application.PeakConquestRegistrations;

public interface IPeakConquestRegistrationReadRepository
{
    // The registrations of clubIds that the user may see: all of those of ownedClubIds, and of the other clubs only the
    // ones the user was chosen for. The same rule as PeakConquestRegistration.EnsureVisibleTo, so change them together.
    Task<PageResult<StoredRegistrationDto>> GetVisibleToAsync(Guid userId, List<Guid> clubIds, List<Guid> ownedClubIds, int page, int pageSize);

    Task<StoredRegistrationDto?> GetByIdAsync(Guid id);
}
