using Games.Application.TraitorGameStatisticsViewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "administrator")]
public sealed class TraitorGameStatisticsViewingController : ControllerBase
{
    private readonly TraitorGameStatisticsViewingQueries _statisticsQueries;

    public TraitorGameStatisticsViewingController(TraitorGameStatisticsViewingQueries statisticsQueries)
    {
        _statisticsQueries = statisticsQueries;
    }

    [HttpGet("statistics")]
    public async Task<ActionResult<TraitorStatisticsOverviewDto>> GetStatistics()
    {
        return await _statisticsQueries.GetStatisticsAsync();
    }
}
