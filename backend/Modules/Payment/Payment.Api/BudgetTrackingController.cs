using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.BudgetTracking;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/budget-plans")]
[Authorize(Roles = "explorer")]
public sealed class BudgetTrackingController : ControllerBase
{
    private readonly BudgetTrackingQueries _trackingQueries;

    public BudgetTrackingController(BudgetTrackingQueries trackingQueries)
    {
        _trackingQueries = trackingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<List<BudgetPlanDto>>> GetMyPlans()
    {
        return await _trackingQueries.GetMyPlansAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BudgetPlanDetailsDto>> GetPlan(Guid id)
    {
        return await _trackingQueries.GetPlanAsync(User.GetUserId(), id);
    }

    // The plans a purchase of the amount made today would take over their budget; the cart asks before buying.
    [HttpGet("exceeded")]
    public async Task<ActionResult<List<BudgetPlanDto>>> GetPlansExceededBy([FromQuery] int amount)
    {
        return await _trackingQueries.GetPlansExceededByAsync(User.GetUserId(), amount);
    }
}
