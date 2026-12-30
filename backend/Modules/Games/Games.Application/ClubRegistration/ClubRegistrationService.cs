using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Games.Application.ClubRegistration;

public sealed class ClubRegistrationService
{
    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IPeakConquestRegistrationRepository _registrationRepository;
    private readonly PeakConquestRegistrar _registrar;
    private readonly ISocialApi _socialApi;
    private readonly IUnitOfWork _unitOfWork;

    public ClubRegistrationService(
        IPeakConquestRepository conquestRepository,
        IPeakConquestRegistrationRepository registrationRepository,
        PeakConquestRegistrar registrar,
        ISocialApi socialApi,
        IUnitOfWork unitOfWork)
    {
        _conquestRepository = conquestRepository;
        _registrationRepository = registrationRepository;
        _registrar = registrar;
        _socialApi = socialApi;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> RegisterAsync(Guid userId, RegisterClubDto dto)
    {
        var roster = await GetRosterAsync(dto.ClubId);
        roster.EnsureOwnedBy(userId);
        var conquest = await GetConquestAsync(dto.ConquestId);
        var currentRegistration = await _registrationRepository.GetActiveOrCompletedAsync(dto.ConquestId, dto.ClubId);
        var badges = new ClubBadges(await _registrationRepository.GetCompletedDifficultiesAsync(dto.ClubId));

        var registration = _registrar.Register(conquest, roster, badges, currentRegistration, dto.ParticipantIds, DateTime.UtcNow);
        _registrationRepository.Add(registration);
        await _unitOfWork.SaveChangesAsync();

        return registration.Id;
    }

    public async Task WithdrawAsync(Guid registrationId, Guid userId, WithdrawRegistrationDto dto)
    {
        var registration = await GetRegistrationAsync(registrationId);
        var roster = await GetRosterAsync(registration.ClubId);
        roster.EnsureOwnedBy(userId);
        var conquest = await GetConquestAsync(registration.ConquestId);

        registration.Withdraw(conquest.Status, dto.LastSeenConquestStatus, dto.LastSeenSolvedChallengeCount);
        await _unitOfWork.SaveChangesAsync();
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

    private async Task<ClubRoster> GetRosterAsync(Guid clubId)
    {
        var club = await _socialApi.GetClubAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return new ClubRoster(club.ClubId, club.OwnerId, club.MemberIds);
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
}
