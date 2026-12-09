using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.SalesAnalytics;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/sales-analytics")]
[Authorize(Roles = "explorer")]
public sealed class SalesAnalyticsController : ControllerBase
{
    private readonly SalesAnalyticsQueries _salesAnalyticsQueries;

    public SalesAnalyticsController(SalesAnalyticsQueries salesAnalyticsQueries)
    {
        _salesAnalyticsQueries = salesAnalyticsQueries;
    }

    // Price ranges come as ranges[0].from=0&ranges[0].to=500&ranges[1].from=...
    [HttpGet]
    public async Task<ActionResult<SalesAnalyticsDto>> GetAnalytics(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] List<PriceRangeDto> ranges)
    {
        return await _salesAnalyticsQueries.GetAnalyticsAsync(User.GetUserId(), from, to, ranges);
    }

    [HttpGet("days/{day}")]
    public async Task<ActionResult<List<TourSalesDto>>> GetDaySales(DateOnly day)
    {
        return await _salesAnalyticsQueries.GetDaySalesAsync(User.GetUserId(), day);
    }
}
