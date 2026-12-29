using Games.Application.QuizLocations;
using Games.Application.TraitorGamePlaying;
using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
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
                Players = game.Players.Select(player => new TraitorGamePlayerDto(player.PlayerId, player.Response)).ToList()
            })
            .FirstOrDefaultAsync();
        if (offer is null)
        {
            return null;
        }

        return new TraitorOfferStateDto(offer.Id, offer.Status, offer.OfferEndsAt, offer.Settings.GameDuration(), offer.FailureReason, offer.Players);
    }

    // Only a started game that the player accepted is found. The traitor and the other players' tasks are not read.
    public async Task<TraitorGameStateDto?> GetGameAsync(Guid gameId, Guid playerId)
    {
        var game = await _dbContext.TraitorGames
            .AsNoTracking()
            .Where(game => game.Id == gameId
                && game.StartedAt != null
                && game.Players.Any(player => player.PlayerId == playerId && player.Response == TraitorGameResponse.Accepted))
            .Select(game => new
            {
                game.Id,
                IsTraitor = game.TraitorId == playerId,
                TasksEndAt = game.TasksEndAt!.Value,
                Players = game.Players.Select(player => new TraitorGamePlayerDto(player.PlayerId, player.Response)).ToList(),
                Tasks = game.Players
                    .Where(player => player.PlayerId == playerId)
                    .SelectMany(player => player.Tasks)
                    .Select(task => new { task.QuizId, IsCorrect = task.Answer == null ? (bool?)null : task.Answer.IsCorrect })
                    .ToList()
            })
            .FirstOrDefaultAsync();
        if (game is null)
        {
            return null;
        }

        var tasks = await GetTasksAsync(game.Tasks.Select(task => new TaskRow(task.QuizId, task.IsCorrect)).ToList());
        return new TraitorGameStateDto(game.Id, game.IsTraitor, game.TasksEndAt, game.Players, tasks);
    }

    // A quiz retired after the start stays a task, so the quizzes are read by ID whatever their state.
    // The distance stays empty here, since it depends on the player's position.
    private async Task<List<TraitorTaskDto>> GetTasksAsync(List<TaskRow> tasks)
    {
        var quizIds = tasks.Select(task => task.QuizId).ToList();
        var quizzes = await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quizIds.Contains(quiz.Id) && quiz.Location != null)
            .Select(quiz => new TaskQuizRow(
                quiz.Id,
                quiz.Name,
                new QuizLocationDto(quiz.Location!.Location.Latitude, quiz.Location.Location.Longitude, quiz.Location.RangeInMeters)))
            .ToDictionaryAsync(quiz => quiz.Id);
        return tasks
            .Select(task => new TraitorTaskDto(
                task.QuizId,
                quizzes.GetValueOrDefault(task.QuizId)?.Name,
                quizzes.GetValueOrDefault(task.QuizId)?.Location,
                task.IsCorrect,
                null))
            .ToList();
    }

    private sealed record TaskRow(Guid QuizId, bool? IsCorrect);

    private sealed record TaskQuizRow(Guid Id, string Name, QuizLocationDto Location);
}
