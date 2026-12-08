using Games.Application.XpHistory;

namespace Games.Application.Challenges;

public interface IXpHistoryReadRepository
{
    Task<XpHistoryDto> GetAsync(Guid playerId, int page, int pageSize);
}
