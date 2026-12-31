using Games.Application.QuizLocations;
using Games.Application.TraitorGameOffering;
using Games.Application.TraitorGamePlaying;
using Games.Application.TraitorGames;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TraitorGames;

internal sealed class TraitorGameReadRepository : ITraitorGameReadRepository
{
    private readonly GamesDbContext _dbContext;

    public TraitorGameReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The latest offer is the one that ends last, since every offer of a game lasts as its settings say from its creation.
    public async Task<TraitorOfferStateDto?> GetLatestOfferAsync(Guid challengeId, Guid playerId)
    {
        var offer = await _dbContext.TraitorGames
            .AsNoTracking()
            .Where(game => game.ChallengeId == challengeId && game.Players.Any(player => player.PlayerId == playerId))
            .OrderByDescending(game => game.OfferEndsAt)
            .Select(game => new
            {
                game.Id,
                game.Status,
                game.OfferEndsAt,
                game.Settings,
                game.FailureReason,
                Players = game.Players.Select(player => new TraitorGamePlayerDto(player.PlayerId, player.Response, player.LeftAt != null)).ToList()
            })
            .FirstOrDefaultAsync();
        if (offer is null)
        {
            return null;
        }

        return new TraitorOfferStateDto(offer.Id, offer.Status, offer.OfferEndsAt, offer.Settings.GameDuration(), offer.Settings.TraitorAbsenceLimit, offer.FailureReason, offer.Players);
    }

    // A quiz retired after the start stays a task, so the quizzes are read by ID whatever their state.
    public Task<List<TraitorTaskQuizDto>> GetTaskQuizzesAsync(List<Guid> quizIds)
    {
        return _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quizIds.Contains(quiz.Id) && quiz.Location != null)
            .Select(quiz => new TraitorTaskQuizDto(
                quiz.Id,
                quiz.Name,
                new QuizLocationDto(quiz.Location!.Location.Latitude, quiz.Location.Location.Longitude, quiz.Location.RangeInMeters)))
            .ToListAsync();
    }
}
