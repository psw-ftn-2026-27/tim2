using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PriceHistoryViewing;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/price-alerts")]
[Authorize(Roles = "explorer")]
public sealed class PriceHistoryViewingController : ControllerBase
{
    private readonly PriceHistoryViewingQueries _historyQueries;

    public PriceHistoryViewingController(PriceHistoryViewingQueries historyQueries)
    {
        _historyQueries = historyQueries;
    }

    [HttpGet("{id:guid}/price-history")]
    public async Task<ActionResult<PriceHistoryDto>> GetHistoryOfAlert(Guid id)
    {
        return await _historyQueries.GetHistoryOfAlertAsync(User.GetUserId(), id);
    }
}
