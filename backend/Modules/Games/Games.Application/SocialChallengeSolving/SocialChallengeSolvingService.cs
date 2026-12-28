using Games.Application.SocialChallengeRuns;
using Games.Application.SocialChallenges;
using Games.Domain.Locations;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Notifications.Contracts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengeSolving;

public sealed class SocialChallengeSolvingService
{
    private readonly ISocialChallengeRepository _challengeRepository;
    private readonly ISocialChallengeRunRepository _runRepository;
    private readonly SocialChallengeSolver _challengeSolver;
    private readonly IPositionsApi _positionsApi;
    private readonly INotificationsApi _notificationsApi;
    private readonly IUnitOfWork _unitOfWork;

    public SocialChallengeSolvingService(
        ISocialChallengeRepository challengeRepository,
        ISocialChallengeRunRepository runRepository,
        SocialChallengeSolver challengeSolver,
        IPositionsApi positionsApi,
        INotificationsApi notificationsApi,
        IUnitOfWork unitOfWork)
    {
        _challengeRepository = challengeRepository;
        _runRepository = runRepository;
        _challengeSolver = challengeSolver;
        _positionsApi = positionsApi;
        _notificationsApi = notificationsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task ActivateAsync(Guid challengeId, Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        if (position is null)
        {
            throw new NotFoundException("Your position is not set. Click on the map to set it.");
        }
        var challenge = await GetChallengeAsync(challengeId);
        var activeRun = await _runRepository.GetActiveByChallengeAsync(challengeId);
        var solvedRun = await _runRepository.GetSolvedByChallengeAndPlayerAsync(challengeId, playerId);

        var newRun = _challengeSolver.Activate(challenge, activeRun, solvedRun, playerId, new Location(position.Latitude, position.Longitude), DateTime.UtcNow);

        if (newRun is not null)
        {
            _runRepository.Add(newRun);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // A missing position does not reject the check: the solver removes the player as if out of range.
    // The player's solved run comes first, so a later run started by other players does not reject the check.
    // The other players are told only after the solved run is saved, since the notification reports what already happened.
    public async Task CheckAsync(Guid challengeId, Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        var challenge = await GetChallengeAsync(challengeId);
        // The solved run is looked up twice: a simultaneous check can solve the run between the first two reads,
        // and then neither of them finds it.
        var run = await _runRepository.GetSolvedByChallengeAndPlayerAsync(challengeId, playerId)
            ?? await _runRepository.GetActiveByChallengeAsync(challengeId)
            ?? await _runRepository.GetSolvedByChallengeAndPlayerAsync(challengeId, playerId);
        if (run is null)
        {
            throw new NotFoundException($"Social challenge {challengeId} has no run you can check.");
        }

        var playerPosition = position is null ? null : new Location(position.Latitude, position.Longitude);
        var recipients = _challengeSolver.Check(challenge, run, playerId, playerPosition, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        foreach (var recipientId in recipients)
        {
            await _notificationsApi.SendAsync(
                recipientId,
                NotificationType.Challenge,
                "Social challenge solved",
                $"{challenge.Name} was solved. You earned {run.EarnedXp} XP.",
                $"/games/play/social/{challengeId}");
        }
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
