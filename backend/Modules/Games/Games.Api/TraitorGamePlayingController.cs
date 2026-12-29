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
    private readonly TraitorGamePlayingService _playingService;
    private readonly TraitorGamePlayingQueries _playingQueries;

    public TraitorGamePlayingController(TraitorGamePlayingService playingService, TraitorGamePlayingQueries playingQueries)
    {
        _playingService = playingService;
        _playingQueries = playingQueries;
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult> Accept(Guid id)
    {
        await _playingService.AcceptAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/decline")]
    public async Task<ActionResult> Decline(Guid id)
    {
        await _playingService.DeclineAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/checks")]
    public async Task<ActionResult> Check(Guid id)
    {
        await _playingService.CheckAsync(id, User.GetUserId());
        return NoContent();
    }

    // Answers without content when the player has no offer on the challenge or declined it.
    [HttpGet("offer")]
    public async Task<ActionResult<TraitorOfferDto?>> GetOffer([FromQuery] Guid challengeId)
    {
        return await _playingQueries.GetOfferAsync(challengeId, User.GetUserId());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TraitorGameDto>> GetGame(Guid id)
    {
        return await _playingQueries.GetGameAsync(id, User.GetUserId());
    }
}
