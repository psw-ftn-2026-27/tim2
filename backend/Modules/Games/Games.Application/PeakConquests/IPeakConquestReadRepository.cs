using Games.Application.PeakConquestBrowsing;
using Games.Application.PeakConquestManagement;
using Shared.Domain;

namespace Games.Application.PeakConquests;

public interface IPeakConquestReadRepository
{
    Task<PageResult<PeakConquestSummaryDto>> GetAllAsync(int page, int pageSize);
    Task<PeakConquestDto?> GetByIdAsync(Guid id);
    Task<PageResult<PublishedPeakConquestSummaryDto>> GetPublishedAsync(int page, int pageSize);
    Task<StoredPublishedPeakConquestDto?> GetPublishedByIdAsync(Guid id);

    // The challenges of a conquest that is or once was published, in the order of their numbers.
    Task<List<PlayerPeakChallengeDto>> GetChallengesAsync(Guid conquestId);
}
