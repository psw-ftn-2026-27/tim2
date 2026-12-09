using Exploration.Application.TourStatistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class TourStatisticsController : ControllerBase
{
    private readonly TourStatisticsQueries _statisticsQueries;

    public TourStatisticsController(TourStatisticsQueries statisticsQueries)
    {
        _statisticsQueries = statisticsQueries;
    }

    [HttpGet("{id:guid}/statistics")]
    public async Task<ActionResult<TourStatisticsDto>> GetStatistics(Guid id)
    {
        return await _statisticsQueries.GetTourStatisticsAsync(id, User.GetUserId());
    }
}
