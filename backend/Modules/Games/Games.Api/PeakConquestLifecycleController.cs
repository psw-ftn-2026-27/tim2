using Games.Application.PeakConquestLifecycle;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/peak-conquests")]
[Authorize(Roles = "administrator")]
public sealed class PeakConquestLifecycleController : ControllerBase
{
    private readonly PeakConquestLifecycleService _lifecycleService;

    public PeakConquestLifecycleController(PeakConquestLifecycleService lifecycleService)
    {
        _lifecycleService = lifecycleService;
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult> Publish(Guid id, PublishPeakConquestDto dto)
    {
        await _lifecycleService.PublishAsync(id, dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/retire")]
    public async Task<ActionResult> Retire(Guid id)
    {
        await _lifecycleService.RetireAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<ActionResult> Archive(Guid id)
    {
        await _lifecycleService.ArchiveAsync(id);
        return NoContent();
    }
}
