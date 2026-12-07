using Games.Application.TreasureHunts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntManagement;

public sealed class TreasureHuntManagementQueries
{
    private readonly ITreasureHuntReadRepository _treasureHuntReadRepository;

    public TreasureHuntManagementQueries(ITreasureHuntReadRepository treasureHuntReadRepository)
    {
        _treasureHuntReadRepository = treasureHuntReadRepository;
    }

    public Task<PageResult<TreasureHuntSummaryDto>> GetAllAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _treasureHuntReadRepository.GetAllAsync(page, pageSize);
    }

    public async Task<TreasureHuntDto> GetByIdAsync(Guid id)
    {
        var treasureHunt = await _treasureHuntReadRepository.GetByIdAsync(id);
        if (treasureHunt is null)
        {
            throw new NotFoundException($"Treasure hunt {id} does not exist.");
        }

        return treasureHunt;
    }
}
