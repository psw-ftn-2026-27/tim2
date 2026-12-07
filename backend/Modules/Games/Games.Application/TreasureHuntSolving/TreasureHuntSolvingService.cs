using Games.Application.Questions;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.Locations;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntSolving;

public sealed class TreasureHuntSolvingService
{
    private const int MaximumExtraRadiusInMeters = 100;

    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly ITreasureHuntAttemptRepository _attemptRepository;
    private readonly TreasureHuntSolver _solver;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TreasureHuntSolvingService(
        ITreasureHuntRepository treasureHuntRepository,
        ITreasureHuntAttemptRepository attemptRepository,
        TreasureHuntSolver solver,
        IPositionsApi positionsApi,
        IUnitOfWork unitOfWork)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _attemptRepository = attemptRepository;
        _solver = solver;
        _positionsApi = positionsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task StartAsync(Guid treasureHuntId, Guid playerId)
    {
        var position = await GetPositionAsync(playerId);
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);
        var playerAttempts = await _attemptRepository.GetAllByTreasureHuntAndPlayerAsync(treasureHuntId, playerId);

        var attempt = _solver.Start(treasureHunt, playerAttempts, position, playerId, DateTime.UtcNow);

        _attemptRepository.Add(attempt);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AnswerAsync(Guid treasureHuntId, Guid playerId, AnswerQuizDto dto)
    {
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);
        var attempt = await GetAttemptInProgressAsync(treasureHuntId, playerId);

        _solver.AnswerQuestion(treasureHunt, attempt, dto.QuestionIndex, dto.OptionIndex, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RetryQuizAsync(Guid treasureHuntId, Guid playerId)
    {
        var attempt = await GetAttemptInProgressAsync(treasureHuntId, playerId);

        attempt.RetryQuiz(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ActivateLocationChallengeAsync(Guid treasureHuntId, Guid playerId)
    {
        var position = await GetPositionAsync(playerId);
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);
        var attempt = await GetAttemptInProgressAsync(treasureHuntId, playerId);
        // Both bounds are included, so the upper bound passed to Next is one more than the maximum.
        var extraRadiusInMeters = Random.Shared.Next(0, MaximumExtraRadiusInMeters + 1);

        _solver.ActivateLocationChallenge(treasureHunt, attempt, position, extraRadiusInMeters, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckAsync(Guid treasureHuntId, Guid playerId)
    {
        var position = await GetPositionAsync(playerId);
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);
        var attempt = await GetAttemptInProgressAsync(treasureHuntId, playerId);

        _solver.SubmitPosition(treasureHunt, attempt, position, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AbandonAsync(Guid treasureHuntId, Guid playerId)
    {
        var attempt = await GetAttemptInProgressAsync(treasureHuntId, playerId);

        attempt.Abandon(DateTime.UtcNow);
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

    private async Task<TreasureHunt> GetTreasureHuntAsync(Guid treasureHuntId)
    {
        var treasureHunt = await _treasureHuntRepository.GetByIdAsync(treasureHuntId);
        if (treasureHunt is null)
        {
            throw new NotFoundException($"Treasure hunt {treasureHuntId} does not exist.");
        }
        return treasureHunt;
    }

    private async Task<TreasureHuntAttempt> GetAttemptInProgressAsync(Guid treasureHuntId, Guid playerId)
    {
        var attempt = await _attemptRepository.GetInProgressAsync(treasureHuntId, playerId);
        if (attempt is null)
        {
            throw new NotFoundException($"You have no attempt of treasure hunt {treasureHuntId} in progress.");
        }
        return attempt;
    }
}
