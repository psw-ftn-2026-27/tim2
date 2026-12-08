using Games.Application.Challenges;

namespace Games.Application.XpHistory;

public sealed class XpHistoryQueries
{
    private readonly IXpHistoryReadRepository _xpHistoryReadRepository;

    public XpHistoryQueries(IXpHistoryReadRepository xpHistoryReadRepository)
    {
        _xpHistoryReadRepository = xpHistoryReadRepository;
    }

    public Task<XpHistoryDto> GetAsync(Guid playerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _xpHistoryReadRepository.GetAsync(playerId, page, pageSize);
    }
}
