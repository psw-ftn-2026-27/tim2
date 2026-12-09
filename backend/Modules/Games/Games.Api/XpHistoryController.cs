using Games.Application.XpHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/xp-history")]
[Authorize(Roles = "explorer")]
public sealed class XpHistoryController : ControllerBase
{
    private readonly XpHistoryQueries _xpHistoryQueries;

    public XpHistoryController(XpHistoryQueries xpHistoryQueries)
    {
        _xpHistoryQueries = xpHistoryQueries;
    }

    [HttpGet]
    public async Task<ActionResult<XpHistoryDto>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _xpHistoryQueries.GetAsync(User.GetUserId(), page, pageSize);
    }
}
