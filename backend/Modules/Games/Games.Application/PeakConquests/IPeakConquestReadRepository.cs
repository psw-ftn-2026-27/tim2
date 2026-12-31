using Games.Application.PeakConquestBrowsing;
using Games.Application.PeakConquestManagement;
using Games.Domain.PeakConquests;
using Shared.Domain;

namespace Games.Application.PeakConquests;

public interface IPeakConquestReadRepository
{
    Task<PageResult<PeakConquestSummaryDto>> GetAllAsync(int page, int pageSize);
    Task<PeakConquestDto?> GetByIdAsync(Guid id);

    // clubId is the club whose registrations the rows show, or null for none. With availableDifficulties the list has only
    // the conquests of these difficulties for which the club has no active or completed registration; null means no filter.
    Task<PageResult<StoredPublishedPeakConquestSummaryDto>> GetPublishedAsync(
        int page, int pageSize, PeakConquestOrder order, Guid? clubId, List<PeakConquestDifficulty>? availableDifficulties);

    Task<StoredPublishedPeakConquestDto?> GetPublishedByIdAsync(Guid id);

    // The challenges of a conquest that is or once was published, in the order of their numbers.
    Task<List<PlayerPeakChallengeDto>> GetChallengesAsync(Guid conquestId);
}
