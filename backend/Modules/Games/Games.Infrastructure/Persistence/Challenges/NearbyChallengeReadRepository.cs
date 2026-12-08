using Games.Application.Challenges;
using Games.Application.NearbyChallenges;
using Games.Domain.HiddenPoints;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Challenges;

internal sealed class NearbyChallengeReadRepository : INearbyChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public NearbyChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Quizzes, social challenges, location challenges and treasure hunts have a location a player can walk to, so the nearby list holds all four.
    // The distance is computed in memory by Location, so the list is sorted after it is loaded.
    public async Task<List<NearbyChallengeDto>> GetNearbyAsync(Guid playerId, double latitude, double longitude, DateTime now)
    {
        var quizRows = await FindQuizRowsAsync(playerId);
        var socialChallenges = await LoadSocialChallengesAsync(playerId, now);
        var locationChallengeRows = await FindLocationChallengeRowsAsync(playerId);
        var treasureHunts = await LoadTreasureHuntsAsync(playerId, now);

        return quizRows
            .Concat(locationChallengeRows)
            .Select(row => ToDto(row, latitude, longitude))
            .Concat(socialChallenges.Select(row => ToDto(row, latitude, longitude, now)))
            .Concat(treasureHunts.Select(row => ToDto(row, latitude, longitude)))
            .OrderBy(challenge => challenge.DistanceInMeters)
            .ThenBy(challenge => challenge.Id)
            .ToList();
    }

    private async Task<List<NearbyRow>> FindQuizRowsAsync(Guid playerId)
    {
        return await _dbContext.Quizzes
            .Where(quiz => quiz.Status == QuizStatus.Published && quiz.Location != null)
            .Select(quiz => new NearbyRow
            {
                Id = quiz.Id,
                Type = ChallengeType.Quiz,
                Name = quiz.Name,
                Xp = quiz.Xp,
                Latitude = quiz.Location!.Location.Latitude,
                Longitude = quiz.Location.Location.Longitude,
                RangeInMeters = quiz.Location.RangeInMeters,
                IsStarted = _dbContext.QuizAttempts
                    .Any(attempt => attempt.QuizId == quiz.Id && attempt.PlayerId == playerId),
                // A player has at most one attempt per quiz, and its EarnedXp is set when the last question is answered.
                EarnedXp = _dbContext.QuizAttempts
                    .Where(attempt => attempt.QuizId == quiz.Id && attempt.PlayerId == playerId)
                    .Select(attempt => attempt.EarnedXp)
                    .FirstOrDefault()
            })
            .ToListAsync();
    }

    // Three short queries instead of one with two subqueries: the challenges, then the player's part in their runs.
    private async Task<List<NearbySocialChallengeRow>> LoadSocialChallengesAsync(Guid playerId, DateTime now)
    {
        var challenges = await LoadPublishedSocialChallengesAsync();
        var inActiveRun = await LoadChallengeIdsInActiveRunAsync(playerId, now);
        var earnedXp = await LoadEarnedXpByChallengeAsync(playerId);

        foreach (var challenge in challenges)
        {
            challenge.IsInActiveRun = inActiveRun.Contains(challenge.Id);
            challenge.EarnedXp = earnedXp.GetValueOrDefault(challenge.Id);
        }
        return challenges;
    }

    private async Task<List<NearbySocialChallengeRow>> LoadPublishedSocialChallengesAsync()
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

    // Only an attempt from the current round counts, so an attempt solved in an earlier round neither marks the row
    // as solved nor brings its earned XP.
    private async Task<List<NearbyRow>> FindLocationChallengeRowsAsync(Guid playerId)
    {
        return await _dbContext.LocationChallenges
            .Where(challenge => challenge.Status == LocationChallengeStatus.Published)
            .Select(challenge => new NearbyRow
            {
                Id = challenge.Id,
                Type = ChallengeType.LocationChallenge,
                Name = challenge.Name,
                Xp = challenge.Xp,
                Latitude = challenge.StartLocation.Latitude,
                Longitude = challenge.StartLocation.Longitude,
                RangeInMeters = HiddenPointLayout.ActivationRangeInMeters,
                IsStarted = _dbContext.LocationChallengeAttempts
                    .Any(attempt => attempt.ChallengeId == challenge.Id
                        && attempt.PlayerId == playerId
                        && attempt.Round == challenge.CurrentRound),
                EarnedXp = _dbContext.LocationChallengeAttempts
                    .Where(attempt => attempt.ChallengeId == challenge.Id
                        && attempt.PlayerId == playerId
                        && attempt.Round == challenge.CurrentRound)
                    .Select(attempt => attempt.EarnedXp)
                    .FirstOrDefault()
            })
            .ToListAsync();
    }

    // Two short queries: the player's attempts that still count, then the treasure hunts. A retired treasure hunt is
    // listed only while the player has an attempt in progress in it, so its attempt can still be finished.
    private async Task<List<NearbyTreasureHuntRow>> LoadTreasureHuntsAsync(Guid playerId, DateTime now)
    {
        var attempts = await LoadCountingTreasureHuntAttemptsAsync(playerId, now);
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
        return treasureHunts;
    }

    // An attempt whose deadline passed no longer counts as in progress, even while it is still stored as in progress.
    private async Task<List<TreasureHuntAttemptRow>> LoadCountingTreasureHuntAttemptsAsync(Guid playerId, DateTime now)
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

    private static NearbyChallengeDto ToDto(NearbyRow row, double latitude, double longitude)
    {
        var distance = DistanceInMeters(row.Latitude, row.Longitude, latitude, longitude);
        return new NearbyChallengeDto(
            row.Id,
            row.Type,
            row.Name,
            row.Xp,
            row.Latitude,
            row.Longitude,
            distance,
            MetersToRange(distance, row.RangeInMeters),
            row.IsStarted,
            row.EarnedXp is not null,
            row.EarnedXp,
            null,
            null);
    }

    // A social challenge counts as started while the player is in its active run; EarnedXp is set only by a solved run.
    private static NearbyChallengeDto ToDto(NearbySocialChallengeRow row, double latitude, double longitude, DateTime now)
    {
        var distance = DistanceInMeters(row.Latitude, row.Longitude, latitude, longitude);
        return new NearbyChallengeDto(
            row.Id,
            ChallengeType.SocialChallenge,
            row.Name,
            row.Xp,
            row.Latitude,
            row.Longitude,
            distance,
            MetersToRange(distance, row.RangeInMeters),
            row.IsInActiveRun,
            row.EarnedXp is not null,
            row.EarnedXp,
            new NearbySocialChallengeDto(
                row.RequiredParticipants,
                row.WindowStart,
                new TimeWindow(row.WindowStart, row.WindowDuration).Contains(now)),
            null);
    }

    // An attempt in progress makes the treasure hunt started, and the completed attempt brings the awarded XP.
    private static NearbyChallengeDto ToDto(NearbyTreasureHuntRow row, double latitude, double longitude)
    {
        var distance = DistanceInMeters(row.Latitude, row.Longitude, latitude, longitude);
        return new NearbyChallengeDto(
            row.Id,
            ChallengeType.TreasureHunt,
            row.Name,
            row.Xp,
            row.Latitude,
            row.Longitude,
            distance,
            MetersToRange(distance, row.RangeInMeters),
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

    private static double DistanceInMeters(double fromLatitude, double fromLongitude, double toLatitude, double toLongitude)
    {
        return new Location(fromLatitude, fromLongitude).DistanceInMetersTo(new Location(toLatitude, toLongitude));
    }

    // 0 when the player is already inside the range; otherwise rounded up, so the player is never told a distance shorter than the real one.
    private static int MetersToRange(double distanceInMeters, int rangeInMeters)
    {
        return (int)Math.Ceiling(Math.Max(0, distanceInMeters - rangeInMeters));
    }

    private sealed class NearbyRow
    {
        public Guid Id { get; init; }
        public ChallengeType Type { get; init; }
        public string Name { get; init; } = null!;
        public int Xp { get; init; }
        public double Latitude { get; init; }
        public double Longitude { get; init; }
        public int RangeInMeters { get; init; }
        public bool IsStarted { get; init; }
        public int? EarnedXp { get; init; }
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

    private sealed class SolvedRunRow
    {
        public Guid ChallengeId { get; init; }
        public DateTime? SolvedAt { get; init; }
        public int? EarnedXp { get; init; }
    }
}
