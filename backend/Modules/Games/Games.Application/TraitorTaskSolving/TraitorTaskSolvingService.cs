using Games.Application.Quizzes;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorTaskSolving;

// The player and their position come from the login and from Positions; the client sends only the game, the quiz
// of the task and the chosen option. When the traitor is gone, only the cancellation of the game is saved. Nothing is
// returned: the page reloads the game to show the stored answer.
public sealed class TraitorTaskSolvingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorTaskSolver _taskSolver;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorTaskSolvingService(
        ITraitorGameRepository gameRepository,
        IQuizRepository quizRepository,
        TraitorTaskSolver taskSolver,
        IPositionsApi positionsApi,
        IUnitOfWork unitOfWork)
    {
        _gameRepository = gameRepository;
        _quizRepository = quizRepository;
        _taskSolver = taskSolver;
        _positionsApi = positionsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task AnswerTaskAsync(Guid gameId, Guid quizId, Guid playerId, AnswerTraitorTaskDto dto)
    {
        var game = await GetGameAsync(gameId);
        var now = DateTime.UtcNow;

        game.EnsureIsPlaying(playerId);
        if (!game.CancelIfTraitorGone(now))
        {
            var position = await GetPositionAsync(playerId);
            var quiz = await GetQuizAsync(quizId);
            _taskSolver.Answer(game, quiz, position, playerId, dto.OptionIndex, now);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Location> GetPositionAsync(Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        if (position is null)
        {
            throw new NotFoundException("Your position is not set. Click on the map to set it.");
        }
        return new Location(position.Latitude, position.Longitude);
    }

    private async Task<TraitorGame> GetGameAsync(Guid gameId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null)
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }
        return game;
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException("The quiz of this task no longer exists, so the task cannot be solved.");
        }
        return quiz;
    }
}
