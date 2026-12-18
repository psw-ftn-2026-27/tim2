using Games.Application.TreasureHuntBadges;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/treasure-hunt-badges")]
[Authorize(Roles = "explorer")]
public sealed class TreasureHuntBadgesController : ControllerBase
{
    private readonly TreasureHuntBadgesQueries _badgesQueries;

    public TreasureHuntBadgesController(TreasureHuntBadgesQueries badgesQueries)
    {
        _badgesQueries = badgesQueries;
    }

    [HttpGet]
    public async Task<ActionResult<List<TreasureHuntBadgeDto>>> Get()
    {
        return await _badgesQueries.GetByPlayerAsync(User.GetUserId());
    }
}
