using Exploration.Application.TourSessionHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-sessions")]
[Authorize(Roles = "explorer")]
public sealed class TourSessionHistoryController : ControllerBase
{
    private readonly TourSessionHistoryQueries _historyQueries;

    public TourSessionHistoryController(TourSessionHistoryQueries historyQueries)
    {
        _historyQueries = historyQueries;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<TourSessionSummaryDto>>> GetMine()
    {
        return await _historyQueries.GetMySessionsAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TourSessionDetailsDto>> GetDetails(Guid id)
    {
        return await _historyQueries.GetSessionDetailsAsync(User.GetUserId(), id);
    }
}
