using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHuntBadges;
using Games.Application.TreasureHunts;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHuntBadges;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntLifecycle;

public sealed class TreasureHuntLifecycleService
{
    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly ITreasureHuntAttemptRepository _attemptRepository;
    private readonly ITreasureHuntBadgeRepository _badgeRepository;
    private readonly TreasureHuntArchiver _archiver;
    private readonly TreasureHuntBadgeAwarder _badgeAwarder;
    private readonly IUnitOfWork _unitOfWork;

    public TreasureHuntLifecycleService(
        ITreasureHuntRepository treasureHuntRepository,
        ITreasureHuntAttemptRepository attemptRepository,
        ITreasureHuntBadgeRepository badgeRepository,
        TreasureHuntArchiver archiver,
        TreasureHuntBadgeAwarder badgeAwarder,
        IUnitOfWork unitOfWork)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _attemptRepository = attemptRepository;
        _badgeRepository = badgeRepository;
        _archiver = archiver;
        _badgeAwarder = badgeAwarder;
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
        var attempts = await _attemptRepository.GetAllByTreasureHuntAsync(treasureHuntId);
        var now = DateTime.UtcNow;

        _archiver.EnsureCanBeArchived(treasureHunt, attemptsInProgress, now);
        treasureHunt.Archive();
        // The badges are written in the same save as the archiving, so either both are stored or neither is.
        _badgeRepository.AddRange(_badgeAwarder.Award(treasureHunt, attempts, now));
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
