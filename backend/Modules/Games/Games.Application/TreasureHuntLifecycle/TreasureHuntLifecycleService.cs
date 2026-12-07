using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntLifecycle;

public sealed class TreasureHuntLifecycleService
{
    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TreasureHuntLifecycleService(ITreasureHuntRepository treasureHuntRepository, IUnitOfWork unitOfWork)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task PublishAsync(Guid treasureHuntId)
    {
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);

        treasureHunt.Publish();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RetireAsync(Guid treasureHuntId)
    {
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);

        treasureHunt.Retire();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid treasureHuntId)
    {
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);

        treasureHunt.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TreasureHunt> GetTreasureHuntAsync(Guid treasureHuntId)
    {
        var treasureHunt = await _treasureHuntRepository.GetByIdAsync(treasureHuntId);
        if (treasureHunt is null)
        {
            throw new NotFoundException($"Treasure hunt {treasureHuntId} does not exist.");
        }
        return treasureHunt;
    }
}
