namespace Identity.Contracts;

public interface IIdentityApi
{
    Task<ExplorerPage> GetExplorersAsync(int page, int pageSize);

    Task<ExplorerSummary?> GetExplorerAsync(Guid userId);

    Task<ExplorerSummary?> GetExplorerByEmailAsync(string email);

    Task<List<ExplorerSummary>> GetExplorersByIdsAsync(IReadOnlyList<Guid> userIds);
}
