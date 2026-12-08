using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntLifecycle;

public sealed class TreasureHuntLifecycleService
{
    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly ITreasureHuntAttemptRepository _attemptRepository;
    private readonly TreasureHuntArchiver _archiver;
    private readonly IUnitOfWork _unitOfWork;

    public TreasureHuntLifecycleService(
        ITreasureHuntRepository treasureHuntRepository,
        ITreasureHuntAttemptRepository attemptRepository,
        TreasureHuntArchiver archiver,
        IUnitOfWork unitOfWork)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _attemptRepository = attemptRepository;
        _archiver = archiver;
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
        var attemptsInProgress = await _attemptRepository.GetAllInProgressByTreasureHuntAsync(treasureHuntId);

        _archiver.EnsureCanBeArchived(treasureHunt, attemptsInProgress, DateTime.UtcNow);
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
