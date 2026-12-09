using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.DiscountBrowsing;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/discounts")]
[Authorize(Roles = "explorer")]
public sealed class DiscountBrowsingController : ControllerBase
{
    private readonly DiscountBrowsingQueries _discountQueries;

    public DiscountBrowsingController(DiscountBrowsingQueries discountQueries)
    {
        _discountQueries = discountQueries;
    }

    [HttpGet("active")]
    public async Task<ActionResult<PageResult<DiscountedTourDto>>> GetDiscountedTours([FromQuery] bool biggestFirst = true, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _discountQueries.GetDiscountedToursAsync(biggestFirst, page, pageSize);
    }
}
