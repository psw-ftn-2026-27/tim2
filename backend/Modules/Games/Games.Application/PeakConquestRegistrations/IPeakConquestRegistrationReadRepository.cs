using Games.Application.ClubRegistration;
using Shared.Domain;

namespace Games.Application.PeakConquestRegistrations;

public interface IPeakConquestRegistrationReadRepository
{
    Task<PageResult<StoredRegistrationDto>> GetByClubsAsync(List<Guid> clubIds, int page, int pageSize);
    Task<StoredRegistrationDto?> GetByIdAsync(Guid id);
}
