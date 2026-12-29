using Games.Application.Challenges;
using Games.Application.NearbyChallenges;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Games.Domain.TimeWindows;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Challenges;

// The social challenge part of the nearby list, split out of NearbyChallengeReadRepository, which calls it.
internal sealed class NearbySocialChallengeReader
{
    private readonly GamesDbContext _dbContext;

    public NearbySocialChallengeReader(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Three short queries instead of one with two subqueries: the challenges, then the player's part in their runs.
    public async Task<List<NearbyChallengeDto>> GetNearbyAsync(Guid playerId, double latitude, double longitude, DateTime now)
    {
        var challenges = await LoadPublishedChallengesAsync();
        var inActiveRun = await LoadChallengeIdsInActiveRunAsync(playerId, now);
        var earnedXp = await LoadEarnedXpByChallengeAsync(playerId);

        foreach (var challenge in challenges)
        {
            challenge.IsInActiveRun = inActiveRun.Contains(challenge.Id);
            challenge.EarnedXp = earnedXp.GetValueOrDefault(challenge.Id);
        }
        return challenges.Select(row => ToDto(row, latitude, longitude, now)).ToList();
    }

    private async Task<List<NearbySocialChallengeRow>> LoadPublishedChallengesAsync()
    {
        return await _dbContext.SocialChallenges
            .Where(challenge => challenge.Status == SocialChallengeStatus.Published && challenge.Location != null)
            .Select(challenge => new NearbySocialChallengeRow
            {
                Id = challenge.Id,
                Name = challenge.Name,
                Xp = challenge.Xp,
                Latitude = challenge.Location!.Latitude,
                Longitude = challenge.Location.Longitude,
                RangeInMeters = challenge.RangeInMeters,
                RequiredParticipants = challenge.RequiredParticipants,
                WindowStart = challenge.Window.Start,
                WindowDuration = challenge.Window.Duration
            })
            .ToListAsync();
    }

    private async Task<HashSet<Guid>> LoadChallengeIdsInActiveRunAsync(Guid playerId, DateTime now)
    {
        var challengeIds = await _dbContext.SocialChallengeRuns
            .Where(run => run.Status == SocialChallengeRunStatus.Active
                && run.EndsAt > now
                && run.Participants.Any(participant => participant.PlayerId == playerId))
            .Select(run => run.ChallengeId)
            .ToListAsync();
        return challengeIds.ToHashSet();
    }

    // A challenge solved more than once (after it was repeated) shows the XP of the latest solution.
    private async Task<Dictionary<Guid, int?>> LoadEarnedXpByChallengeAsync(Guid playerId)
    {
        var solvedRuns = await _dbContext.SocialChallengeRuns
            .Where(run => run.Status == SocialChallengeRunStatus.Solved
                && run.Participants.Any(participant => participant.PlayerId == playerId))
            .Select(run => new SolvedRunRow { ChallengeId = run.ChallengeId, SolvedAt = run.SolvedAt, EarnedXp = run.EarnedXp })
            .ToListAsync();
        return solvedRuns
            .GroupBy(run => run.ChallengeId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(run => run.SolvedAt).First().EarnedXp);
    }

    // A social challenge counts as started while the player is in its active run; EarnedXp is set only by a solved run.
    private static NearbyChallengeDto ToDto(NearbySocialChallengeRow row, double latitude, double longitude, DateTime now)
    {
        var distance = NearbyChallengeReadRepository.DistanceInMeters(row.Latitude, row.Longitude, latitude, longitude);
        return new NearbyChallengeDto(
            row.Id,
            ChallengeType.SocialChallenge,
            row.Name,
            row.Xp,
            row.Latitude,
            row.Longitude,
            distance,
            NearbyChallengeReadRepository.MetersToRange(distance, row.RangeInMeters),
            row.IsInActiveRun,
            row.EarnedXp is not null,
            row.EarnedXp,
            new NearbySocialChallengeDto(
                row.RequiredParticipants,
                row.WindowStart,
                new TimeWindow(row.WindowStart, row.WindowDuration).Contains(now)),
            null);
    }

    private sealed class NearbySocialChallengeRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public int Xp { get; init; }
        public double Latitude { get; init; }
        public double Longitude { get; init; }
        public int RangeInMeters { get; init; }
        public int RequiredParticipants { get; init; }
        public TimeOnly WindowStart { get; init; }
        public TimeSpan WindowDuration { get; init; }
        // Filled after loading, from the player's runs.
        public bool IsInActiveRun { get; set; }
        public int? EarnedXp { get; set; }
    }

    private sealed class SolvedRunRow
    {
        public Guid ChallengeId { get; init; }
        public DateTime? SolvedAt { get; init; }
        public int? EarnedXp { get; init; }
    }
}
