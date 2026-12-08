using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.DiscountBrowsing;

namespace Payment.Api;

[ApiController]
[Route("api/payment/discounts")]
[Authorize]
public sealed class DiscountBrowsingController : ControllerBase
{
    private readonly DiscountBrowsingQueries _discountQueries;

    public DiscountBrowsingController(DiscountBrowsingQueries discountQueries)
    {
        _discountQueries = discountQueries;
    }

    [HttpGet("active")]
    public async Task<ActionResult<List<DiscountedTourDto>>> GetDiscountedTours()
    {
        return await _discountQueries.GetDiscountedToursAsync();
    }
}
