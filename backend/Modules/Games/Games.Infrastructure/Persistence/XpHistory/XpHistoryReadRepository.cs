using Games.Application.Challenges;
using Games.Application.XpHistory;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.XpHistory;

internal sealed class XpHistoryReadRepository : IXpHistoryReadRepository
{
    private readonly GamesDbContext _dbContext;

    public XpHistoryReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The total, the count and the page are three queries built on the same filter, so they all count only solutions that brought XP.
    public async Task<XpHistoryDto> GetAsync(Guid playerId, int page, int pageSize)
    {
        var gains = SelectGains(playerId);

        var totalXp = await gains.SumAsync(row => row.Xp);
        var totalCount = await gains.CountAsync();
        var rows = await gains
            .OrderByDescending(row => row.EarnedAt)
            .ThenBy(row => row.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rows.Select(ToDto).ToList();
        return new XpHistoryDto(totalXp, new PageResult<XpGainDto>(items, totalCount));
    }

    // All five sources are projected to the same row shape, so the database sums, counts and pages them as one list.
    private IQueryable<GainRow> SelectGains(Guid playerId)
    {
        return SelectQuizGains(playerId)
            .Concat(SelectLocationChallengeGains(playerId))
            .Concat(SelectSocialChallengeGains(playerId))
            .Concat(SelectPeakChallengeGains(playerId))
            .Concat(SelectTreasureHuntGains(playerId));
    }

    // The name is read by ID, so a gain whose quiz was deleted stays in the list without a name.
    private IQueryable<GainRow> SelectQuizGains(Guid playerId)
    {
        return _dbContext.QuizAttempts
            .Where(attempt => attempt.PlayerId == playerId && attempt.EarnedXp > 0)
            .Select(attempt => new GainRow
            {
                Id = attempt.Id,
                Source = ChallengeType.Quiz,
                ChallengeName = _dbContext.Quizzes
                    .Where(quiz => quiz.Id == attempt.QuizId)
                    .Select(quiz => quiz.Name)
                    .FirstOrDefault(),
                Xp = attempt.EarnedXp!.Value,
                EarnedAt = attempt.SolvedAt!.Value
            });
    }

    // Each round of a location challenge has its own attempt, so every solved round is a gain of its own.
    private IQueryable<GainRow> SelectLocationChallengeGains(Guid playerId)
    {
        return _dbContext.LocationChallengeAttempts
            .Where(attempt => attempt.PlayerId == playerId && attempt.EarnedXp > 0)
            .Select(attempt => new GainRow
            {
                Id = attempt.Id,
                Source = ChallengeType.LocationChallenge,
                ChallengeName = _dbContext.LocationChallenges
                    .Where(challenge => challenge.Id == attempt.ChallengeId)
                    .Select(challenge => challenge.Name)
                    .FirstOrDefault(),
                Xp = attempt.EarnedXp!.Value,
                EarnedAt = attempt.SolvedAt!.Value
            });
    }

    // A solved run brings its XP to every player who was in it when it was solved.
    private IQueryable<GainRow> SelectSocialChallengeGains(Guid playerId)
    {
        return _dbContext.SocialChallengeRuns
            .Where(run => run.Status == SocialChallengeRunStatus.Solved
                && run.EarnedXp > 0
                && run.Participants.Any(participant => participant.PlayerId == playerId))
            .Select(run => new GainRow
            {
                Id = run.Id,
                Source = ChallengeType.SocialChallenge,
                ChallengeName = _dbContext.SocialChallenges
                    .Where(challenge => challenge.Id == run.ChallengeId)
                    .Select(challenge => challenge.Name)
                    .FirstOrDefault(),
                Xp = run.EarnedXp!.Value,
                EarnedAt = run.SolvedAt!.Value
            });
    }

    // A challenge of a peak conquest is a social challenge too. A participant who already had its XP earned none, so for
    // that player this solution is not a gain.
    private IQueryable<GainRow> SelectPeakChallengeGains(Guid playerId)
    {
        return _dbContext.PeakConquestRegistrations
            .SelectMany(registration => registration.Attempts)
            .SelectMany(
                attempt => attempt.Participants.Where(participant => participant.PlayerId == playerId && participant.EarnedXp > 0),
                (attempt, participant) => new GainRow
                {
                    Id = participant.Id,
                    Source = ChallengeType.SocialChallenge,
                    ChallengeName = _dbContext.Set<PeakChallenge>()
                        .Where(challenge => challenge.Id == attempt.ChallengeId)
                        .Select(challenge => challenge.Content.Name)
                        .FirstOrDefault(),
                    Xp = participant.EarnedXp!.Value,
                    EarnedAt = attempt.SolvedAt!.Value
                });
    }

    // Only a completed attempt awards XP; an abandoned or expired one is not a gain.
    private IQueryable<GainRow> SelectTreasureHuntGains(Guid playerId)
    {
        return _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.PlayerId == playerId
                && attempt.Status == TreasureHuntAttemptStatus.Completed
                && attempt.AwardedXp > 0)
            .Select(attempt => new GainRow
            {
                Id = attempt.Id,
                Source = ChallengeType.TreasureHunt,
                ChallengeName = _dbContext.TreasureHunts
                    .Where(treasureHunt => treasureHunt.Id == attempt.TreasureHuntId)
                    .Select(treasureHunt => treasureHunt.Name)
                    .FirstOrDefault(),
                Xp = attempt.AwardedXp!.Value,
                EarnedAt = attempt.CompletedAt!.Value
            });
    }

    private static XpGainDto ToDto(GainRow row)
    {
        return new XpGainDto(row.Source, row.ChallengeName, row.Xp, row.EarnedAt);
    }

    private sealed class GainRow
    {
        public Guid Id { get; init; }
        public ChallengeType Source { get; init; }
        public string? ChallengeName { get; init; }
        public int Xp { get; init; }
        public DateTime EarnedAt { get; init; }
    }
}
