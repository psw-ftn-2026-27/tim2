using Exploration.Application.TourSessionHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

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
    public async Task<ActionResult<PageResult<TourSessionSummaryDto>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _historyQueries.GetMySessionsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("mine/statistics")]
    public async Task<ActionResult<TourSessionStatisticsDto>> GetMyStatistics()
    {
        return await _historyQueries.GetMyStatisticsAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TourSessionDetailsDto>> GetDetails(Guid id)
    {
        return await _historyQueries.GetSessionDetailsAsync(User.GetUserId(), id);
    }
}
