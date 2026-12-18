using Exploration.Application.TourBrowsing;
using Exploration.Application.TourReviews;
using Exploration.Application.Tours;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize]
public sealed class TourBrowsingController : ControllerBase
{
    private readonly TourBrowsingQueries _browsingQueries;

    public TourBrowsingController(TourBrowsingQueries browsingQueries)
    {
        _browsingQueries = browsingQueries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<PageResult<TourDto>>> GetPublished(
        [FromQuery] TourSearchDto search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _browsingQueries.GetPublishedAsync(search, page, pageSize);
    }

    [HttpGet("published/by-location")]
    public async Task<ActionResult<PageResult<LocatedTourDto>>> GetPublishedByLocation(
        [FromQuery] TourLocationSearchDto search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _browsingQueries.GetPublishedByLocationAsync(search, page, pageSize);
    }

    [HttpGet("featured")]
    [AllowAnonymous]
    public async Task<ActionResult<List<FeaturedTourDto>>> GetFeatured()
    {
        return await _browsingQueries.GetFeaturedAsync();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TourDetailsDto>> GetDetails(Guid id)
    {
        return await _browsingQueries.GetTourDetailsAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/reviews/statistics")]
    public async Task<ActionResult<TourReviewStatisticsDto>> GetReviewStatistics(Guid id)
    {
        return await _browsingQueries.GetTourReviewStatisticsAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<PageResult<TourReviewDto>>> GetReviews(
        Guid id,
        [FromQuery] TourReviewSortDto sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _browsingQueries.GetTourReviewsAsync(id, User.GetUserId(), sort, page, pageSize);
    }
}
