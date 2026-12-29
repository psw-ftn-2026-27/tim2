using Games.Application.PeakConquestManagement;
using Shared.Domain;

namespace Games.Application.PeakConquests;

public interface IPeakConquestReadRepository
{
    Task<PageResult<PeakConquestSummaryDto>> GetAllAsync(int page, int pageSize);
    Task<PeakConquestDto?> GetByIdAsync(Guid id);
}
