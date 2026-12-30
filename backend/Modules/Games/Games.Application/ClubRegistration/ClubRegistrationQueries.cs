using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Games.Application.ClubRegistration;

// Stored data is projected. The conquest and the registrations are loaded only for the values their own rules give:
// the minimum team size, the missing badges, the state of a registration and who still takes part in it.
public sealed class ClubRegistrationQueries
{
    private const string UnknownPlayer = "Unknown player";
    private const int MaximumIdsPerIdentityCall = 100;

    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IPeakConquestReadRepository _conquestReadRepository;
    private readonly IPeakConquestRegistrationRepository _registrationRepository;
    private readonly IPeakConquestRegistrationReadRepository _registrationReadRepository;
    private readonly ISocialApi _socialApi;
    private readonly IIdentityApi _identityApi;

    public ClubRegistrationQueries(
        IPeakConquestRepository conquestRepository,
        IPeakConquestReadRepository conquestReadRepository,
        IPeakConquestRegistrationRepository registrationRepository,
        IPeakConquestRegistrationReadRepository registrationReadRepository,
        ISocialApi socialApi,
        IIdentityApi identityApi)
    {
        _conquestRepository = conquestRepository;
        _conquestReadRepository = conquestReadRepository;
        _registrationRepository = registrationRepository;
        _registrationReadRepository = registrationReadRepository;
        _socialApi = socialApi;
        _identityApi = identityApi;
    }

    public async Task<List<OwnedClubDto>> GetOwnedClubsAsync(Guid userId)
    {
        var clubs = await _socialApi.GetClubsByOwnerAsync(userId);
        return clubs.Select(club => new OwnedClubDto(club.ClubId, club.Name)).ToList();
    }

    public async Task<ClubForRegistrationDto> GetClubForRegistrationAsync(Guid conquestId, Guid clubId, Guid userId)
    {
        var club = await GetClubAsync(clubId);
        ToRoster(club).EnsureOwnedBy(userId);
        var conquest = await _conquestRepository.GetPublishedByIdAsync(conquestId);
        if (conquest is null)
        {
            throw new NotFoundException($"Peak conquest {conquestId} is not available.");
        }

        var activeRegistration = await _registrationRepository.GetActiveAsync(conquestId, clubId);
        // Clubs cannot earn badges yet, so every club has none.
        var missingBadges = conquest.MissingBadges(new ClubBadges(0, 0));
        var emails = await GetEmailsAsync(club.MemberIds);
        return new ClubForRegistrationDto(
            club.MemberIds
                .Select(memberId => new ClubMemberDto(memberId, emails.GetValueOrDefault(memberId, UnknownPlayer)))
                .OrderBy(member => member.Email)
                .ToList(),
            activeRegistration?.Id,
            missingBadges is null ? null : new MissingBadgesDto(missingBadges.Count, missingBadges.Difficulty));
    }

    // Only the clubs the user is a member of now are asked for, so the registrations of a deleted club, or of one the
    // user has left, are not shown.
    public async Task<PageResult<RegistrationSummaryDto>> GetRegistrationsAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var clubs = await _socialApi.GetClubsByMemberAsync(userId);
        var ownedClubIds = clubs.Where(club => ToRoster(club).IsOwnedBy(userId)).Select(club => club.ClubId).ToList();
        var clubNames = clubs.ToDictionary(club => club.ClubId, club => club.Name);
        var stored = await _registrationReadRepository.GetVisibleToAsync(userId, clubNames.Keys.ToList(), ownedClubIds, page, pageSize);
        var registrations = await _registrationRepository.GetByIdsAsync(stored.Items.Select(row => row.Id).ToList());
        var registrationsById = registrations.ToDictionary(registration => registration.Id);
        var items = stored.Items
            .Select(row => new RegistrationSummaryDto(
                row.Id,
                row.ConquestName,
                clubNames[row.ClubId],
                registrationsById[row.Id].StateFor(row.ConquestStatus),
                row.RegisteredAt))
            .ToList();

        return new PageResult<RegistrationSummaryDto>(items, stored.TotalCount);
    }

    public async Task<RegistrationDto> GetRegistrationAsync(Guid registrationId, Guid userId)
    {
        var stored = await _registrationReadRepository.GetByIdAsync(registrationId);
        if (stored is null)
        {
            throw new NotFoundException($"Registration {registrationId} does not exist.");
        }
        var club = await GetClubAsync(stored.ClubId);
        var roster = ToRoster(club);
        // A conquest with a registration cannot be deleted, so both of them exist.
        var registration = (await _registrationRepository.GetByIdAsync(registrationId))!;
        registration.EnsureVisibleTo(roster, userId);

        var minimumTeamSize = (await _conquestRepository.GetByIdAsync(stored.ConquestId))!.MinimumTeamSize();
        var isActive = registration.IsActive(stored.ConquestStatus);
        var currentParticipants = registration.CurrentParticipants(roster);
        var emails = await GetEmailsAsync(registration.ParticipantIds);
        var challenges = await _conquestReadRepository.GetChallengesAsync(stored.ConquestId);
        return new RegistrationDto(
            stored.Id,
            stored.ConquestId,
            stored.ConquestName,
            stored.ConquestStatus,
            club.Name,
            registration.StateFor(stored.ConquestStatus),
            stored.RegisteredAt,
            minimumTeamSize,
            isActive && currentParticipants.Count < minimumTeamSize,
            roster.IsOwnedBy(userId),
            registration.ParticipantIds
                .Select(participantId => new RegistrationParticipantDto(
                    participantId,
                    emails.GetValueOrDefault(participantId, UnknownPlayer),
                    currentParticipants.Contains(participantId)))
                .OrderBy(participant => participant.Email)
                .ToList(),
            challenges);
    }

    private async Task<ClubSummary> GetClubAsync(Guid clubId)
    {
        var club = await _socialApi.GetClubAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }

    private static ClubRoster ToRoster(ClubSummary club)
    {
        return new ClubRoster(club.ClubId, club.OwnerId, club.MemberIds);
    }

    // Identity takes at most 100 IDs in one call, so a larger club takes several. It leaves out a user who is no
    // longer an explorer, so such a user has no email here.
    private async Task<Dictionary<Guid, string>> GetEmailsAsync(List<Guid> userIds)
    {
        var emails = new Dictionary<Guid, string>();
        foreach (var ids in userIds.Chunk(MaximumIdsPerIdentityCall))
        {
            foreach (var explorer in await _identityApi.GetExplorersByIdsAsync(ids))
            {
                emails[explorer.UserId] = explorer.Email;
            }
        }
        return emails;
    }
}
