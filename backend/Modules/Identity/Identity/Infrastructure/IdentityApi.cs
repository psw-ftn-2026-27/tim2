using Identity.Contracts;
using Identity.Core;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure;

internal sealed class IdentityApi : IIdentityApi
{
    private const string ExplorerRole = "explorer";
    private const int MaxExplorersByIds = 100;

    private readonly IdentityModuleDbContext _dbContext;

    public IdentityApi(IdentityModuleDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ExplorerPage> GetExplorersAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var explorers = Explorers();

        var totalCount = await explorers.CountAsync();
        var items = await explorers
            .OrderBy(user => user.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new ExplorerSummary(user.Id, user.Email!))
            .ToListAsync();

        return new ExplorerPage(items, totalCount);
    }

    public Task<ExplorerSummary?> GetExplorerAsync(Guid userId)
    {
        return Explorers()
            .Where(user => user.Id == userId)
            .Select(user => new ExplorerSummary(user.Id, user.Email!))
            .FirstOrDefaultAsync();
    }

    public Task<ExplorerSummary?> GetExplorerByEmailAsync(string email)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();

        return Explorers()
            .Where(user => user.NormalizedEmail == normalizedEmail)
            .Select(user => new ExplorerSummary(user.Id, user.Email!))
            .FirstOrDefaultAsync();
    }

    public async Task<List<ExplorerSummary>> GetExplorersByIdsAsync(IReadOnlyList<Guid> userIds)
    {
        var distinctIds = userIds.Distinct().ToList();

        if (distinctIds.Count == 0)
        {
            return [];
        }

        if (distinctIds.Count > MaxExplorersByIds)
        {
            throw new ArgumentException(
                $"At most {MaxExplorersByIds} distinct user IDs can be requested at once.", nameof(userIds));
        }

        return await Explorers()
            .Where(user => distinctIds.Contains(user.Id))
            .Select(user => new ExplorerSummary(user.Id, user.Email!))
            .ToListAsync();
    }

    public Task<List<ExplorerSummary>> SearchExplorersByEmailAsync(string emailPart)
    {
        var normalizedPart = emailPart.Trim().ToUpperInvariant();

        // Only the part before the @ is searched, so "gmail" does not load every Gmail user.
        return Explorers()
            .Where(user => user.NormalizedEmail!.Substring(0, user.NormalizedEmail.IndexOf("@")).Contains(normalizedPart))
            .Select(user => new ExplorerSummary(user.Id, user.Email!))
            .ToListAsync();
    }

    private IQueryable<ApplicationUser> Explorers()
    {
        return from user in _dbContext.Users
               join userRole in _dbContext.UserRoles on user.Id equals userRole.UserId
               join role in _dbContext.Roles on userRole.RoleId equals role.Id
               where role.Name == ExplorerRole
               select user;
    }
}
