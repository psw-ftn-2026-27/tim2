using Shared.Domain;

namespace Games.Application.XpHistory;

// TotalXp is the sum of all the player's gains, not only of the gains on this page.
public sealed record XpHistoryDto(
    int TotalXp,
    PageResult<XpGainDto> Gains);
