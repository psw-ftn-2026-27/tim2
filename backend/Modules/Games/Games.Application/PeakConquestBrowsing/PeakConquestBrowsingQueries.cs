using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Games.Application.PeakConquestBrowsing;

public sealed class PeakConquestBrowsingQueries
{
    private readonly IPeakConquestReadRepository _conquestReadRepository;
    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IPeakConquestRegistrationReadRepository _registrationReadRepository;
    private readonly IPeakConquestRegistrationRepository _registrationRepository;
    private readonly ISocialApi _socialApi;

    public PeakConquestBrowsingQueries(
        IPeakConquestReadRepository conquestReadRepository,
        IPeakConquestRepository conquestRepository,
        IPeakConquestRegistrationReadRepository registrationReadRepository,
        IPeakConquestRegistrationRepository registrationRepository,
        ISocialApi socialApi)
    {
        _conquestReadRepository = conquestReadRepository;
        _conquestRepository = conquestRepository;
        _registrationReadRepository = registrationReadRepository;
        _registrationRepository = registrationRepository;
        _socialApi = socialApi;
    }

    // Without a club the rows have no state, and onlyAvailable changes nothing.
    public async Task<PageResult<PublishedPeakConquestSummaryDto>> GetPublishedAsync(
        int page, int pageSize, PeakConquestOrder order, Guid? clubId, bool onlyAvailable, Guid userId)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        if (clubId is not null)
        {
            return await GetPublishedForClubAsync(page, pageSize, order, clubId.Value, onlyAvailable, userId);
        }

        var stored = await _conquestReadRepository.GetPublishedAsync(page, pageSize, order, null, null);
        var items = stored.Items.Select(row => ToDto(row, null, null)).ToList();
        return new PageResult<PublishedPeakConquestSummaryDto>(items, stored.TotalCount);
    }

    public async Task<List<ClubBadgeDto>> GetClubBadgesAsync(Guid clubId, Guid userId)
    {
        await EnsureClubIsOwnedByAsync(clubId, userId);
        return await _registrationReadRepository.GetClubBadgesAsync(clubId);
    }

    // A conquest that is not published gets the same answer as a missing one. The conquest is loaded because the
    // minimum team size is its own rule.
    public async Task<PublishedPeakConquestDto> GetPublishedByIdAsync(Guid id)
    {
        var conquest = await _conquestRepository.GetPublishedByIdAsync(id);
        var stored = await _conquestReadRepository.GetPublishedByIdAsync(id);
        if (conquest is null || stored is null)
        {
            throw new NotFoundException($"Peak conquest {id} is not available.");
        }

        return new PublishedPeakConquestDto(
            stored.Id,
            stored.Name,
            stored.Description,
            stored.Difficulty,
            conquest.MinimumTeamSize(),
            stored.Challenges);
    }

    private async Task<PageResult<PublishedPeakConquestSummaryDto>> GetPublishedForClubAsync(
        int page, int pageSize, PeakConquestOrder order, Guid clubId, bool onlyAvailable, Guid userId)
    {
        await EnsureClubIsOwnedByAsync(clubId, userId);
        var badges = new ClubBadges(await _registrationRepository.GetCompletedDifficultiesAsync(clubId));
        var shortages = Enum.GetValues<PeakConquestDifficulty>().ToDictionary(difficulty => difficulty, badges.MissingFor);
        var allowedDifficulties = shortages.Where(entry => entry.Value is null).Select(entry => entry.Key).ToList();
        var stored = await _conquestReadRepository.GetPublishedAsync(
            page, pageSize, order, clubId, onlyAvailable ? allowedDifficulties : null);
        var items = stored.Items
            .Select(row => ToDto(row, ToState(row.RegistrationStatus, shortages[row.Difficulty]), shortages[row.Difficulty]))
            .ToList();
        return new PageResult<PublishedPeakConquestSummaryDto>(items, stored.TotalCount);
    }

    // The filter for available conquests in PeakConquestReadRepository keeps the same rule, so change them together.
    private static ClubConquestState ToState(PeakConquestRegistrationStatus? registrationStatus, BadgeShortage? shortage)
    {
        if (registrationStatus == PeakConquestRegistrationStatus.Completed)
        {
            return ClubConquestState.Completed;
        }
        if (registrationStatus == PeakConquestRegistrationStatus.Active)
        {
            return ClubConquestState.Registered;
        }
        return shortage is null ? ClubConquestState.Available : ClubConquestState.MissingBadges;
    }

    private static PublishedPeakConquestSummaryDto ToDto(
        StoredPublishedPeakConquestSummaryDto row, ClubConquestState? state, BadgeShortage? shortage)
    {
        return new PublishedPeakConquestSummaryDto(
            row.Id,
            row.Name,
            row.Difficulty,
            row.ChallengeCount,
            row.SolvedByClubCount,
            state,
            state == ClubConquestState.MissingBadges ? new MissingBadgesDto(shortage!.Count, shortage.Difficulty) : null);
    }

    private async Task EnsureClubIsOwnedByAsync(Guid clubId, Guid userId)
    {
        var club = await _socialApi.GetClubAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        new ClubRoster(club.ClubId, club.OwnerId, club.MemberIds).EnsureOwnedBy(userId);
    }
}
