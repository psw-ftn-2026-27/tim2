namespace Identity.Contracts;

public interface IIdentityApi
{
    Task<ExplorerPage> GetExplorersAsync(int page, int pageSize);

    Task<ExplorerSummary?> GetExplorerAsync(Guid userId);

    Task<ExplorerSummary?> GetExplorerByEmailAsync(string email);

    Task<List<ExplorerSummary>> GetExplorersByIdsAsync(IReadOnlyList<Guid> userIds);

    /// <summary>
    /// Every explorer whose email contains the given text before the @, regardless of letter case.
    /// </summary>
    Task<List<ExplorerSummary>> SearchExplorersByEmailAsync(string emailPart);
}
