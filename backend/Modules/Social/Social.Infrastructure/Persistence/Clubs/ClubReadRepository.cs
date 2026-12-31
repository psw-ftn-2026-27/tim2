using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Infrastructure.Persistence.Clubs;

internal sealed class ClubReadRepository : IClubReadRepository
{
    private readonly SocialDbContext _dbContext;

    public ClubReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ClubDto>> GetByOwnerAsync(Guid ownerId)
    {
        return ProjectToDtos(_dbContext.Clubs.Where(club => club.OwnerId == ownerId)).ToListAsync();
    }

    public Task<List<ClubWithMembersDto>> GetWithMembersByOwnerAsync(Guid ownerId)
    {
        return ProjectToDtosWithMembers(_dbContext.Clubs.Where(club => club.OwnerId == ownerId)).ToListAsync();
    }

    // The owner is not stored among the members, so the clubs the user owns are asked for separately.
    public Task<List<ClubWithMembersDto>> GetWithMembersByMemberAsync(Guid userId)
    {
        var clubs = _dbContext.Clubs.Where(club => club.OwnerId == userId || club.Members.Any(member => member.UserId == userId));

        return ProjectToDtosWithMembers(clubs).ToListAsync();
    }

    public Task<PageResult<ClubDto>> GetAllAsync(int page, int pageSize)
    {
        return GetPageAsync(_dbContext.Clubs, page, pageSize);
    }

    // The user's own clubs are left out; GetByOwnerAsync lists them.
    public Task<PageResult<ClubDto>> GetJoinedAsync(Guid userId, int page, int pageSize)
    {
        var joined = _dbContext.Clubs.Where(club => club.Members.Any(member => member.UserId == userId));

        return GetPageAsync(joined, page, pageSize);
    }

    public async Task<PageResult<Guid>> GetMemberIdsAsync(Guid clubId, int page, int pageSize)
    {
        var members = _dbContext.Clubs
            .Where(club => club.Id == clubId)
            .SelectMany(club => club.Members);

        var totalCount = await members.CountAsync();
        var items = await members
            .OrderBy(member => member.JoinedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(member => member.UserId)
            .ToListAsync();

        return new PageResult<Guid>(items, totalCount);
    }

    private static async Task<PageResult<ClubDto>> GetPageAsync(IQueryable<Club> clubs, int page, int pageSize)
    {
        var totalCount = await clubs.CountAsync();
        var items = await ProjectToDtos(clubs)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<ClubDto>(items, totalCount);
    }

    private static IQueryable<ClubDto> ProjectToDtos(IQueryable<Club> clubs)
    {
        return clubs
            .OrderBy(club => club.Name)
            .Select(club => new ClubDto(club.Id, club.OwnerId, club.Name, club.Description, club.Images));
    }

    private static IQueryable<ClubWithMembersDto> ProjectToDtosWithMembers(IQueryable<Club> clubs)
    {
        return clubs
            .OrderBy(club => club.Name)
            .Select(club => new ClubWithMembersDto(
                club.Id,
                club.OwnerId,
                club.Name,
                club.Members.Select(member => member.UserId).ToList()));
    }
}
