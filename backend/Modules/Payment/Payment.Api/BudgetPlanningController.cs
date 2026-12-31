using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.BudgetPlanning;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/budget-plans")]
[Authorize(Roles = "explorer")]
public sealed class BudgetPlanningController : ControllerBase
{
    private readonly BudgetPlanningService _planningService;

    public BudgetPlanningController(BudgetPlanningService planningService)
    {
        _planningService = planningService;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateBudgetPlanDto dto)
    {
        return await _planningService.CreatePlanAsync(User.GetUserId(), dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateBudgetPlanDto dto)
    {
        await _planningService.UpdatePlanAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _planningService.DeletePlanAsync(User.GetUserId(), id);
        return NoContent();
    }
}
