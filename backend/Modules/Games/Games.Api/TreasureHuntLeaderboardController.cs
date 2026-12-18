using Games.Application.TreasureHuntLeaderboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

// Both roles read the leaderboard, so it has its own controller instead of joining the administrator controllers.
[ApiController]
[Route("api/games/treasure-hunts")]
[Authorize(Roles = "administrator,explorer")]
public sealed class TreasureHuntLeaderboardController : ControllerBase
{
    private readonly TreasureHuntLeaderboardQueries _leaderboardQueries;

    public TreasureHuntLeaderboardController(TreasureHuntLeaderboardQueries leaderboardQueries)
    {
        _leaderboardQueries = leaderboardQueries;
    }

    [HttpGet("{id:guid}/leaderboard")]
    public async Task<ActionResult<TreasureHuntLeaderboardDto>> GetLeaderboard(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _leaderboardQueries.GetLeaderboardAsync(id, User.GetUserId(), page, pageSize);
    }
}
