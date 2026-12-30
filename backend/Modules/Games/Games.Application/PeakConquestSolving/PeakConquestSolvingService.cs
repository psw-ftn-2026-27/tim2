using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Notifications.Contracts;
using Positions.Contracts;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Games.Application.PeakConquestSolving;

public sealed class PeakConquestSolvingService
{
    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IPeakConquestRegistrationRepository _registrationRepository;
    private readonly PeakChallengeSolver _challengeSolver;
    private readonly ISocialApi _socialApi;
    private readonly IPositionsApi _positionsApi;
    private readonly INotificationsApi _notificationsApi;
    private readonly IUnitOfWork _unitOfWork;

    public PeakConquestSolvingService(
        IPeakConquestRepository conquestRepository,
        IPeakConquestRegistrationRepository registrationRepository,
        PeakChallengeSolver challengeSolver,
        ISocialApi socialApi,
        IPositionsApi positionsApi,
        INotificationsApi notificationsApi,
        IUnitOfWork unitOfWork)
    {
        _conquestRepository = conquestRepository;
        _registrationRepository = registrationRepository;
        _challengeSolver = challengeSolver;
        _socialApi = socialApi;
        _positionsApi = positionsApi;
        _notificationsApi = notificationsApi;
        _unitOfWork = unitOfWork;
    }

    // The challenge comes from the page, so a player does not join the next one if this one was solved in the meantime.
    public async Task JoinAsync(Guid registrationId, Guid challengeId, Guid playerId)
    {
        var registration = await GetRegistrationAsync(registrationId);
        var conquest = await GetConquestAsync(registration.ConquestId);
        var roster = await GetRosterAsync(registration.ClubId);
        registration.EnsureVisibleTo(roster, playerId);
        var position = await GetPositionAsync(playerId);
        if (position is null)
        {
            throw new NotFoundException("Your position is not set. Click on the map to set it.");
        }

        _challengeSolver.Join(conquest, registration, challengeId, roster, playerId, position, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // A missing position does not reject the check: the solver removes the player as if out of range.
    // The participants are told only after the solution is saved, since the notification reports what already happened.
    public async Task CheckAsync(Guid registrationId, Guid challengeId, Guid playerId)
    {
        var position = await GetPositionAsync(playerId);
        var registration = await GetRegistrationAsync(registrationId);
        // The conquest must be loaded before the awarded players. Every solution changes the conquest's row, but its
        // concurrency token catches only the changes made after the row was loaded. In the opposite order, another club
        // could solve the challenge between the two reads: its players would be missing from the list, the token would
        // already be the new one, and a player who is in both clubs would get the XP twice.
        var conquest = await GetConquestAsync(registration.ConquestId);
        var roster = await GetRosterAsync(registration.ClubId);
        registration.EnsureVisibleTo(roster, playerId);
        var awardedPlayerIds = await _registrationRepository.GetAwardedPlayerIdsAsync(challengeId);

        var recipients = _challengeSolver.Check(
            conquest, registration, challengeId, roster, awardedPlayerIds, playerId, position, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        await NotifySolvedAsync(recipients, conquest, challengeId, registrationId);
    }

    private async Task NotifySolvedAsync(
        IReadOnlyList<PeakChallengeParticipant> recipients, PeakConquest conquest, Guid challengeId, Guid registrationId)
    {
        // Without recipients nothing was solved, and the challenge from the page may not even belong to this conquest.
        if (recipients.Count == 0)
        {
            return;
        }

        var challengeName = conquest.Challenges.Single(challenge => challenge.Id == challengeId).Content.Name;
        foreach (var recipient in recipients)
        {
            await _notificationsApi.SendAsync(
                recipient.PlayerId,
                NotificationType.Challenge,
                "Peak conquest challenge solved",
                recipient.EarnedXp is null
                    ? $"{challengeName} was solved. You already got the XP for it before."
                    : $"{challengeName} was solved. You earned {recipient.EarnedXp} XP.",
                $"/games/play/peak-conquest-registrations/{registrationId}");
        }
    }

    private async Task<Location?> GetPositionAsync(Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        return position is null ? null : new Location(position.Latitude, position.Longitude);
    }

    private async Task<PeakConquestRegistration> GetRegistrationAsync(Guid registrationId)
    {
        var registration = await _registrationRepository.GetByIdAsync(registrationId);
        if (registration is null)
        {
            throw new NotFoundException($"Registration {registrationId} does not exist.");
        }
        return registration;
    }

    private async Task<PeakConquest> GetConquestAsync(Guid conquestId)
    {
        var conquest = await _conquestRepository.GetByIdAsync(conquestId);
        if (conquest is null)
        {
            throw new NotFoundException($"Peak conquest {conquestId} does not exist.");
        }
        return conquest;
    }

    private async Task<ClubRoster> GetRosterAsync(Guid clubId)
    {
        var club = await _socialApi.GetClubAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return new ClubRoster(club.ClubId, club.OwnerId, club.MemberIds);
    }
}
