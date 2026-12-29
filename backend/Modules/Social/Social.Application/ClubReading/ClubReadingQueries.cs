using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;

namespace Social.Application.ClubReading;

public sealed class ClubReadingQueries
{
    private const string UnknownUser = "Unknown user";

    private readonly IClubReadRepository _clubReadRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IIdentityApi _identityApi;

    public ClubReadingQueries(
        IClubReadRepository clubReadRepository,
        IClubRepository clubRepository,
        IIdentityApi identityApi)
    {
        _clubReadRepository = clubReadRepository;
        _clubRepository = clubRepository;
        _identityApi = identityApi;
    }

    public Task<PageResult<ClubDto>> GetAllAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _clubReadRepository.GetAllAsync(page, pageSize);
    }

    public Task<PageResult<ClubDto>> GetJoinedAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _clubReadRepository.GetJoinedAsync(userId, page, pageSize);
    }

    // The club is loaded because who counts as a member is a rule of the aggregate (IsMember).
    public async Task<ClubDetailsDto> GetByIdAsync(Guid clubId, Guid userId)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }

        return new ClubDetailsDto(
            club.Id,
            club.OwnerId,
            await GetEmailAsync(club.OwnerId),
            club.Name,
            club.Description,
            club.Images,
            club.IsMember(userId));
    }

    // The owner is not among these members, the page shows them apart.
    public async Task<PageResult<ClubMemberDto>> GetMembersAsync(Guid clubId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var memberIds = await _clubReadRepository.GetMemberIdsAsync(clubId, page, pageSize);
        var explorers = await _identityApi.GetExplorersByIdsAsync(memberIds.Items);
        var emails = explorers.ToDictionary(explorer => explorer.UserId, explorer => explorer.Email);
        var members = memberIds.Items
            .Select(memberId => new ClubMemberDto(memberId, emails.GetValueOrDefault(memberId, UnknownUser)))
            .ToList();

        return new PageResult<ClubMemberDto>(members, memberIds.TotalCount);
    }

    private async Task<string> GetEmailAsync(Guid userId)
    {
        var explorer = await _identityApi.GetExplorerAsync(userId);
        return explorer?.Email ?? UnknownUser;
    }
}
