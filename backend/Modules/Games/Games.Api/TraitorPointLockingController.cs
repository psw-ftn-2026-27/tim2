using Games.Application.TraitorPointLocking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

// A point is named by the ID of its quiz, as a task is.
[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "explorer")]
public sealed class TraitorPointLockingController : ControllerBase
{
    private readonly TraitorPointLockingService _lockingService;
    private readonly TraitorPointLockingQueries _lockingQueries;

    public TraitorPointLockingController(TraitorPointLockingService lockingService, TraitorPointLockingQueries lockingQueries)
    {
        _lockingService = lockingService;
        _lockingQueries = lockingQueries;
    }

    [HttpPost("{id:guid}/points/{quizId:guid}/locks")]
    public async Task<ActionResult> LockPoint(Guid id, Guid quizId)
    {
        await _lockingService.LockPointAsync(id, quizId, User.GetUserId());
        return NoContent();
    }

    [HttpGet("{id:guid}/lock-options")]
    public async Task<ActionResult<TraitorLockOptionsDto>> GetLockOptions(Guid id)
    {
        return await _lockingQueries.GetLockOptionsAsync(id, User.GetUserId());
    }
}
