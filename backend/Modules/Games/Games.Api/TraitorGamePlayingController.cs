using Games.Application.TraitorGamePlaying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "explorer")]
public sealed class TraitorGamePlayingController : ControllerBase
{
    private readonly TraitorGamePlayingQueries _playingQueries;

    public TraitorGamePlayingController(TraitorGamePlayingQueries playingQueries)
    {
        _playingQueries = playingQueries;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TraitorGameDto>> GetGame(Guid id)
    {
        return await _playingQueries.GetGameAsync(id, User.GetUserId());
    }
}
