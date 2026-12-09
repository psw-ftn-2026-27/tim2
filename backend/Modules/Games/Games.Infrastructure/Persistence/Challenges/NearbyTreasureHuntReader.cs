using Games.Application.Challenges;
using Games.Application.NearbyChallenges;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Challenges;

// The treasure hunt part of the nearby list, split out of NearbyChallengeReadRepository, which calls it.
internal sealed class NearbyTreasureHuntReader
{
    private readonly GamesDbContext _dbContext;

    public NearbyTreasureHuntReader(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Two short queries: the player's attempts that still count, then the treasure hunts. A retired treasure hunt is
    // listed only while the player has an attempt in progress in it, so its attempt can still be finished.
    public async Task<List<NearbyChallengeDto>> GetNearbyAsync(Guid playerId, double latitude, double longitude, DateTime now)
    {
        var attempts = await LoadCountingAttemptsAsync(playerId, now);
        var inProgress = attempts
            .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.InProgress)
            .ToDictionary(attempt => attempt.TreasureHuntId);
        var awardedXp = attempts
            .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed)
            .ToDictionary(attempt => attempt.TreasureHuntId, attempt => attempt.AwardedXp);

        var treasureHunts = await LoadVisibleTreasureHuntsAsync(inProgress.Keys.ToList());
        foreach (var treasureHunt in treasureHunts)
        {
            treasureHunt.AttemptInProgress = inProgress.GetValueOrDefault(treasureHunt.Id);
            treasureHunt.AwardedXp = awardedXp.GetValueOrDefault(treasureHunt.Id);
        }
        return treasureHunts.Select(row => ToDto(row, latitude, longitude)).ToList();
    }

    // An attempt whose deadline passed no longer counts as in progress, even while it is still stored as in progress.
    private async Task<List<TreasureHuntAttemptRow>> LoadCountingAttemptsAsync(Guid playerId, DateTime now)
    {
        return await _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.PlayerId == playerId
                && ((attempt.Status == TreasureHuntAttemptStatus.InProgress && attempt.DeadlineAt > now)
                    || attempt.Status == TreasureHuntAttemptStatus.Completed))
            .Select(attempt => new TreasureHuntAttemptRow
            {
                TreasureHuntId = attempt.TreasureHuntId,
                Status = attempt.Status,
                CurrentChallengeIndex = attempt.CurrentChallengeIndex,
                DeadlineAt = attempt.DeadlineAt,
                AwardedXp = attempt.AwardedXp
            })
            .ToListAsync();
    }

    // The start of a treasure hunt is its quiz, so the location and the range come from the quiz.
    private async Task<List<NearbyTreasureHuntRow>> LoadVisibleTreasureHuntsAsync(List<Guid> idsInProgress)
    {
        return await _dbContext.TreasureHunts
            .Where(treasureHunt => treasureHunt.Status == TreasureHuntStatus.Published
                || (treasureHunt.Status == TreasureHuntStatus.Retired && idsInProgress.Contains(treasureHunt.Id)))
            .Select(treasureHunt => new NearbyTreasureHuntRow
            {
                Id = treasureHunt.Id,
                Name = treasureHunt.Name,
                Description = treasureHunt.Description,
                Xp = treasureHunt.Xp,
                Latitude = treasureHunt.Quiz.Location.Location.Latitude,
                Longitude = treasureHunt.Quiz.Location.Location.Longitude,
                RangeInMeters = treasureHunt.Quiz.Location.RangeInMeters,
                ChallengeCount = 1 + treasureHunt.LocationChallenges.Count
            })
            .ToListAsync();
    }

    // An attempt in progress makes the treasure hunt started, and the completed attempt brings the awarded XP.
    private static NearbyChallengeDto ToDto(NearbyTreasureHuntRow row, double latitude, double longitude)
    {
        var distance = NearbyChallengeReadRepository.DistanceInMeters(row.Latitude, row.Longitude, latitude, longitude);
        return new NearbyChallengeDto(
            row.Id,
            ChallengeType.TreasureHunt,
            row.Name,
            row.Xp,
            row.Latitude,
            row.Longitude,
            distance,
            NearbyChallengeReadRepository.MetersToRange(distance, row.RangeInMeters),
            row.AttemptInProgress is not null,
            row.AwardedXp is not null,
            row.AwardedXp,
            null,
            new NearbyTreasureHuntDto(
                row.Description,
                row.ChallengeCount,
                row.AttemptInProgress?.CurrentChallengeIndex,
                row.AttemptInProgress?.DeadlineAt));
    }

    private sealed class NearbyTreasureHuntRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string Description { get; init; } = null!;
        public int Xp { get; init; }
        public double Latitude { get; init; }
        public double Longitude { get; init; }
        public int RangeInMeters { get; init; }
        public int ChallengeCount { get; init; }
        // Filled after loading, from the player's attempts.
        public TreasureHuntAttemptRow? AttemptInProgress { get; set; }
        public int? AwardedXp { get; set; }
    }

    private sealed class TreasureHuntAttemptRow
    {
        public Guid TreasureHuntId { get; init; }
        public TreasureHuntAttemptStatus Status { get; init; }
        public int CurrentChallengeIndex { get; init; }
        public DateTime DeadlineAt { get; init; }
        public int? AwardedXp { get; init; }
    }
}
