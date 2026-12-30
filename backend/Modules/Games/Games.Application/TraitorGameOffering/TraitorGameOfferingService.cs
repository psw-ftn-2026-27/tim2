using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGameOffering;

// Every command may be the one that starts the game, so each one records the answer or the check and then, only if
// the game can start, loads the published quizzes and draws the players, the quizzes and their questions.
public sealed class TraitorGameOfferingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly ISocialChallengeRepository _challengeRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorGameOrganizer _organizer;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorGameOfferingService(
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
        var now = DateTime.UtcNow;

        _organizer.Accept(game, challenge, otherGames, playerId, new Location(position.Latitude, position.Longitude), now);
        await StartIfReadyAsync(game, challenge, now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeclineAsync(Guid gameId, Guid playerId)
    {
        var game = await GetGameAsync(gameId);
        var challenge = await GetChallengeAsync(game.ChallengeId);
        var now = DateTime.UtcNow;

        game.Decline(playerId, now);
        await StartIfReadyAsync(game, challenge, now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckAsync(Guid gameId, Guid playerId)
    {
        var game = await GetGameAsync(gameId);
        var challenge = await GetChallengeAsync(game.ChallengeId);

        game.EnsureIsInOffer(playerId);
        await StartIfReadyAsync(game, challenge, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // Most checks come while nothing can start, so the published quizzes are loaded only when the game can start.
    private async Task StartIfReadyAsync(TraitorGame game, SocialChallenge challenge, DateTime now)
    {
        game.FailIfCannotStart(now);
        if (!game.IsReadyToStart(now))
        {
            return;
        }

        var quizzes = await _quizRepository.GetPublishedWithLocationAsync();
        _organizer.StartIfReady(game, challenge, quizzes, TraitorGameDrawer.Draw(game, quizzes), now);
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
