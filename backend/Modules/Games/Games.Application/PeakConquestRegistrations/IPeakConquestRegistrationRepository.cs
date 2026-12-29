using Games.Domain.PeakConquestRegistrations;

namespace Games.Application.PeakConquestRegistrations;

public interface IPeakConquestRegistrationRepository
{
    Task<PeakConquestRegistration?> GetByIdAsync(Guid id);
    Task<List<PeakConquestRegistration>> GetByIdsAsync(List<Guid> ids);
    Task<PeakConquestRegistration?> GetActiveAsync(Guid conquestId, Guid clubId);
    Task<bool> ExistsForConquestAsync(Guid conquestId);
    void Add(PeakConquestRegistration registration);
}
