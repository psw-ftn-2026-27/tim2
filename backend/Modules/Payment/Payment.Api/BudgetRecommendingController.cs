using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.BudgetRecommending;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/budget-plans")]
[Authorize(Roles = "explorer")]
public sealed class BudgetRecommendingController : ControllerBase
{
    private readonly BudgetRecommendingQueries _recommendingQueries;

    public BudgetRecommendingController(BudgetRecommendingQueries recommendingQueries)
    {
        _recommendingQueries = recommendingQueries;
    }

    [HttpGet("{id:guid}/recommendations")]
    public async Task<ActionResult<BudgetRecommendationsDto>> GetRecommendations(Guid id)
    {
        return await _recommendingQueries.GetRecommendationsAsync(User.GetUserId(), id);
    }
}
