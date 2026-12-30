using Games.Application.PeakConquestSolving;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/peak-conquest-registrations")]
[Authorize(Roles = "explorer")]
public sealed class PeakConquestSolvingController : ControllerBase
{
    private readonly PeakConquestSolvingService _solvingService;

    public PeakConquestSolvingController(PeakConquestSolvingService solvingService)
    {
        _solvingService = solvingService;
    }

    [HttpPost("{id:guid}/challenges/{challengeId:guid}/join")]
    public async Task<ActionResult> Join(Guid id, Guid challengeId)
    {
        await _solvingService.JoinAsync(id, challengeId, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/challenges/{challengeId:guid}/checks")]
    public async Task<ActionResult> Check(Guid id, Guid challengeId)
    {
        await _solvingService.CheckAsync(id, challengeId, User.GetUserId());
        return NoContent();
    }
}
