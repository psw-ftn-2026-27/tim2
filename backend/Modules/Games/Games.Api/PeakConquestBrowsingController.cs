using Games.Application.PeakConquestBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

// Has its own prefix, because the administrator's list and details already take the same routes under peak-conquests.
[ApiController]
[Route("api/games/published-peak-conquests")]
[Authorize(Roles = "explorer")]
public sealed class PeakConquestBrowsingController : ControllerBase
{
    private readonly PeakConquestBrowsingQueries _browsingQueries;

    public PeakConquestBrowsingController(PeakConquestBrowsingQueries browsingQueries)
    {
        _browsingQueries = browsingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PublishedPeakConquestSummaryDto>>> GetPublished(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _browsingQueries.GetPublishedAsync(page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PublishedPeakConquestDto>> GetPublishedById(Guid id)
    {
        return await _browsingQueries.GetPublishedByIdAsync(id);
    }
}
