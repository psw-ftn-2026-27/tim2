using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.DiscountManagement;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/discounts")]
[Authorize(Roles = "explorer")]
public sealed class DiscountManagementController : ControllerBase
{
    private readonly DiscountManagementService _discountService;
    private readonly DiscountManagementQueries _discountQueries;

    public DiscountManagementController(DiscountManagementService discountService, DiscountManagementQueries discountQueries)
    {
        _discountService = discountService;
        _discountQueries = discountQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateDiscountDto dto)
    {
        return await _discountService.CreateDiscountAsync(User.GetUserId(), dto);
    }

    [HttpGet]
    public async Task<ActionResult<List<DiscountDto>>> GetMyDiscounts()
    {
        return await _discountQueries.GetMyDiscountsAsync(User.GetUserId());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateDiscountDto dto)
    {
        await _discountService.UpdateDiscountAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _discountService.DeleteDiscountAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("{id:guid}/end")]
    public async Task<ActionResult> EndEarly(Guid id)
    {
        await _discountService.EndDiscountEarlyAsync(User.GetUserId(), id);
        return NoContent();
    }
}
