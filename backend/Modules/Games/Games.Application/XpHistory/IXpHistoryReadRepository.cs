namespace Games.Application.XpHistory;

public interface IXpHistoryReadRepository
{
    Task<XpHistoryDto> GetAsync(Guid playerId, int page, int pageSize);
}
