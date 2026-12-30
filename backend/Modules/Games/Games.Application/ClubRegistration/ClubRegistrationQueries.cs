using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Games.Application.ClubRegistration;

// The conquest is loaded for its difficulty, for which ClubBadges gives the missing badges.
public sealed class ClubRegistrationQueries
{
    private const string UnknownPlayer = "Unknown player";
    private const int MaximumIdsPerIdentityCall = 100;

    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IPeakConquestRegistrationRepository _registrationRepository;
    private readonly ISocialApi _socialApi;
    private readonly IIdentityApi _identityApi;

    public ClubRegistrationQueries(
        IPeakConquestRepository conquestRepository,
        IPeakConquestRegistrationRepository registrationRepository,
        ISocialApi socialApi,
        IIdentityApi identityApi)
    {
        _conquestRepository = conquestRepository;
        _registrationRepository = registrationRepository;
        _socialApi = socialApi;
        _identityApi = identityApi;
    }

    // Sorted here, because Social does not promise any order.
    public async Task<List<OwnedClubDto>> GetOwnedClubsAsync(Guid userId)
    {
        var clubs = await _socialApi.GetClubsByOwnerAsync(userId);
        return clubs
            .OrderBy(club => club.Name)
            .ThenBy(club => club.ClubId)
            .Select(club => new OwnedClubDto(club.ClubId, club.Name))
            .ToList();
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

        var registration = await _registrationRepository.GetActiveOrCompletedAsync(conquestId, clubId);
        var hasCompletedConquest = registration?.Status == PeakConquestRegistrationStatus.Completed;
        var badges = new ClubBadges(await _registrationRepository.GetCompletedDifficultiesAsync(clubId));
        var missingBadges = badges.MissingFor(conquest.Difficulty);
        var emails = await GetEmailsAsync(club.MemberIds);
        return new ClubForRegistrationDto(
            club.MemberIds
                .Select(memberId => new ClubMemberDto(memberId, emails.GetValueOrDefault(memberId, UnknownPlayer)))
                .OrderBy(member => member.Email)
                .ToList(),
            hasCompletedConquest ? null : registration?.Id,
            hasCompletedConquest,
            missingBadges is null ? null : new MissingBadgesDto(missingBadges.Count, missingBadges.Difficulty));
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
