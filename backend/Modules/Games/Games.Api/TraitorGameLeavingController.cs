using Games.Application.TraitorGameLeaving;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "explorer")]
public sealed class TraitorGameLeavingController : ControllerBase
{
    private readonly TraitorGameLeavingService _leavingService;

    public TraitorGameLeavingController(TraitorGameLeavingService leavingService)
    {
        _leavingService = leavingService;
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<ActionResult> Leave(Guid id)
    {
        await _leavingService.LeaveAsync(id, User.GetUserId());
        return NoContent();
    }
}
