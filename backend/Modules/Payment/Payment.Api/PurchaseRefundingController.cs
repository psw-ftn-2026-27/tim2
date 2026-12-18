using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PurchaseRefunding;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/purchases")]
[Authorize(Roles = "explorer")]
public sealed class PurchaseRefundingController : ControllerBase
{
    private readonly PurchaseRefundingService _purchaseRefundingService;

    public PurchaseRefundingController(PurchaseRefundingService purchaseRefundingService)
    {
        _purchaseRefundingService = purchaseRefundingService;
    }

    [HttpPost("tours/{tourId:guid}/refund")]
    public async Task<ActionResult> Refund(Guid tourId)
    {
        await _purchaseRefundingService.RefundAsync(User.GetUserId(), tourId);
        return NoContent();
    }
}
