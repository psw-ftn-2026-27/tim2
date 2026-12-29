using Exploration.Application.TourLocationSearchAnalytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tour-location-searches")]
[Authorize(Roles = "explorer")]
public sealed class TourLocationSearchAnalyticsController : ControllerBase
{
    private readonly TourLocationSearchAnalyticsQueries _analyticsQueries;

    public TourLocationSearchAnalyticsController(TourLocationSearchAnalyticsQueries analyticsQueries)
    {
        _analyticsQueries = analyticsQueries;
    }

    [HttpGet("analytics")]
    public async Task<ActionResult<LocationSearchAnalyticsDto>> GetAnalytics(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double radiusKm,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetLocationSearchAnalyticsAsync(latitude, longitude, radiusKm, from, to);
    }

    [HttpGet("zones/{row:int}/{column:int}")]
    public async Task<ActionResult<ZoneDetailsDto>> GetZoneDetails(
        int row,
        int column,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        return await _analyticsQueries.GetZoneDetailsAsync(row, column, from, to);
    }
}
