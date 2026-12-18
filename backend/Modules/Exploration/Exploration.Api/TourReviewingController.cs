using Exploration.Application.TourReviewing;
using Exploration.Application.TourReviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class TourReviewingController : ControllerBase
{
    private readonly TourReviewingService _reviewingService;
    private readonly TourReviewingQueries _reviewingQueries;

    public TourReviewingController(TourReviewingService reviewingService, TourReviewingQueries reviewingQueries)
    {
        _reviewingService = reviewingService;
        _reviewingQueries = reviewingQueries;
    }

    [HttpGet("{id:guid}/reviews/mine")]
    public async Task<ActionResult<TourReviewDto?>> GetMine(Guid id)
    {
        return await _reviewingQueries.GetMyReviewAsync(User.GetUserId(), id);
    }

    [HttpPost("{id:guid}/reviews")]
    public async Task<ActionResult> Write(Guid id, TourReviewDataDto dto)
    {
        await _reviewingService.WriteReviewAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpPut("{id:guid}/reviews/mine")]
    public async Task<ActionResult> Edit(Guid id, TourReviewDataDto dto)
    {
        await _reviewingService.EditReviewAsync(User.GetUserId(), id, dto);
        return NoContent();
    }
}
