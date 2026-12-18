using Games.Application.TreasureHuntManagement;
using Shared.Domain;

namespace Games.Application.TreasureHunts;

public interface ITreasureHuntReadRepository
{
    Task<PageResult<TreasureHuntSummaryDto>> GetAllAsync(int page, int pageSize);
    Task<TreasureHuntDto?> GetByIdAsync(Guid id);
}
