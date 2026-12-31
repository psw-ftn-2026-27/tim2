using Exploration.Application.RegionOfferOverview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/preferred-regions")]
[Authorize(Roles = "explorer")]
public sealed class RegionOfferOverviewController : ControllerBase
{
    private readonly RegionOfferOverviewQueries _overviewQueries;

    public RegionOfferOverviewController(RegionOfferOverviewQueries overviewQueries)
    {
        _overviewQueries = overviewQueries;
    }

    [HttpGet("{id:guid}/offer")]
    public async Task<ActionResult<RegionOfferDto>> Get(Guid id)
    {
        return await _overviewQueries.GetAsync(User.GetUserId(), id);
    }
}
