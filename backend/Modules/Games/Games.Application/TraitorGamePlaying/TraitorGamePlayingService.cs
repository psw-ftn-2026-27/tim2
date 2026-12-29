using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGamePlaying;

// Every command may be the one that starts the game, so each one records the answer or the check, loads the published
// quizzes and draws the players, the quizzes and their questions; the organizer decides whether the draw is used.
public sealed class TraitorGamePlayingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly ISocialChallengeRepository _challengeRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorGameOrganizer _organizer;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorGamePlayingService(
        ITraitorGameRepository gameRepository,
        ISocialChallengeRepository challengeRepository,
        IQuizRepository quizRepository,
        TraitorGameOrganizer organizer,
        IPositionsApi positionsApi,
        IUnitOfWork unitOfWork)
    {
        _gameRepository = gameRepository;
        _challengeRepository = challengeRepository;
        _quizRepository = quizRepository;
        _organizer = organizer;
        _positionsApi = positionsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task AcceptAsync(Guid gameId, Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        if (position is null)
        {
            throw new NotFoundException("Your position is not set. Click on the map to set it.");
        }
        var game = await GetGameAsync(gameId);
        var challenge = await GetChallengeAsync(game.ChallengeId);
        var otherGames = await _gameRepository.GetUnfinishedAcceptedByPlayerAsync(playerId, gameId);
        var quizzes = await _quizRepository.GetPublishedWithLocationAsync();
        var now = DateTime.UtcNow;

        _organizer.Accept(game, challenge, otherGames, playerId, new Location(position.Latitude, position.Longitude), now);
        _organizer.StartIfReady(game, challenge, quizzes, Draw(game, quizzes), now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeclineAsync(Guid gameId, Guid playerId)
    {
        var game = await GetGameAsync(gameId);
        var challenge = await GetChallengeAsync(game.ChallengeId);
        var quizzes = await _quizRepository.GetPublishedWithLocationAsync();
        var now = DateTime.UtcNow;

        game.Decline(playerId, now);
        _organizer.StartIfReady(game, challenge, quizzes, Draw(game, quizzes), now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckAsync(Guid gameId, Guid playerId)
    {
        var game = await GetGameAsync(gameId);
        var challenge = await GetChallengeAsync(game.ChallengeId);
        var quizzes = await _quizRepository.GetPublishedWithLocationAsync();

        game.EnsureIsInOffer(playerId);
        _organizer.StartIfReady(game, challenge, quizzes, Draw(game, quizzes), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private static TraitorGameDraw Draw(TraitorGame game, List<Quiz> quizzes)
    {
        return new TraitorGameDraw(ShufflePlayers(game), ShufflePlayers(game), ShufflePoints(quizzes));
    }

    private static Guid[] ShufflePlayers(TraitorGame game)
    {
        var playerIds = game.Players.Select(player => player.PlayerId).ToArray();
        Random.Shared.Shuffle(playerIds);
        return playerIds;
    }

    private static List<TraitorTaskPoint> ShufflePoints(List<Quiz> quizzes)
    {
        var shuffledQuizzes = quizzes.ToArray();
        Random.Shared.Shuffle(shuffledQuizzes);
        return shuffledQuizzes
            .Select(quiz =>
            {
                var questionIndexes = Enumerable.Range(0, quiz.Questions.Count).ToArray();
                Random.Shared.Shuffle(questionIndexes);
                return new TraitorTaskPoint(quiz.Id, questionIndexes);
            })
            .ToList();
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

    private async Task<SocialChallenge> GetChallengeAsync(Guid challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge is null)
        {
            throw new NotFoundException($"Social challenge {challengeId} does not exist.");
        }
        return challenge;
    }
}
