using Games.Application.Quizzes;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorTaskSolving;

// Opening a task uses the aggregates, because the domain decides whether the player may see the question,
// but it changes nothing, so opening the same task again gives the same question.
public sealed class TraitorTaskSolvingQueries
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorTaskSolver _taskSolver;
    private readonly IPositionsApi _positionsApi;

    public TraitorTaskSolvingQueries(
        ITraitorGameRepository gameRepository,
        IQuizRepository quizRepository,
        TraitorTaskSolver taskSolver,
        IPositionsApi positionsApi)
    {
        _gameRepository = gameRepository;
        _quizRepository = quizRepository;
        _taskSolver = taskSolver;
        _positionsApi = positionsApi;
    }

    public async Task<TraitorTaskQuestionDto> OpenTaskAsync(Guid gameId, Guid quizId, Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        if (position is null)
        {
            throw new NotFoundException("Your position is not set. Click on the map to set it.");
        }
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null)
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException("The quiz of this task no longer exists, so the task cannot be solved.");
        }

        var question = _taskSolver.Open(game, quiz, new Location(position.Latitude, position.Longitude), playerId, DateTime.UtcNow);
        return new TraitorTaskQuestionDto(question.Text, question.Options.Select(option => option.Text).ToList());
    }
}
