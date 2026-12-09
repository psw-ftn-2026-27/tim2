using Games.Application.Challenges;
using Games.Application.NearbyChallenges;
using Games.Domain.HiddenPoints;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Challenges;

internal sealed class NearbyChallengeReadRepository : INearbyChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;
    private readonly NearbySocialChallengeReader _socialChallengeReader;
    private readonly NearbyTreasureHuntReader _treasureHuntReader;

    public NearbyChallengeReadRepository(
        GamesDbContext dbContext,
        NearbySocialChallengeReader socialChallengeReader,
        NearbyTreasureHuntReader treasureHuntReader)
    {
        _dbContext = dbContext;
        _socialChallengeReader = socialChallengeReader;
        _treasureHuntReader = treasureHuntReader;
    }

    // Quizzes, social challenges, location challenges and treasure hunts have a location a player can walk to, so the nearby list holds all four.
    // The distance is computed in memory by Location, so the list is sorted after it is loaded.
    public async Task<List<NearbyChallengeDto>> GetNearbyAsync(Guid playerId, double latitude, double longitude, DateTime now)
    {
        var quizRows = await FindQuizRowsAsync(playerId);
        var socialChallenges = await _socialChallengeReader.GetNearbyAsync(playerId, latitude, longitude, now);
        var locationChallengeRows = await FindLocationChallengeRowsAsync(playerId);
        var treasureHunts = await _treasureHuntReader.GetNearbyAsync(playerId, latitude, longitude, now);

        return quizRows
            .Concat(locationChallengeRows)
            .Select(row => ToDto(row, latitude, longitude))
            .Concat(socialChallenges)
            .Concat(treasureHunts)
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

    // Internal so that NearbySocialChallengeReader and NearbyTreasureHuntReader compute the distance and the range the same way.
    internal static double DistanceInMeters(double fromLatitude, double fromLongitude, double toLatitude, double toLongitude)
    {
        return new Location(fromLatitude, fromLongitude).DistanceInMetersTo(new Location(toLatitude, toLongitude));
    }

    // 0 when the player is already inside the range; otherwise rounded up, so the player is never told a distance shorter than the real one.
    internal static int MetersToRange(double distanceInMeters, int rangeInMeters)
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
}
