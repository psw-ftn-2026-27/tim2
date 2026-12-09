using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.CartPricing;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/shopping")]
[Authorize(Roles = "explorer")]
public sealed class CartPricingController : ControllerBase
{
    private readonly CartPricingQueries _cartPricingQueries;

    public CartPricingController(CartPricingQueries cartPricingQueries)
    {
        _cartPricingQueries = cartPricingQueries;
    }

    [HttpGet("cart/gift-cards/{giftCardId:guid}")]
    public async Task<ActionResult<CartWithGiftCardDto>> GetCartWithGiftCard(Guid giftCardId, [FromQuery] string? couponCode)
    {
        return await _cartPricingQueries.GetCartWithGiftCardAsync(User.GetUserId(), giftCardId, couponCode);
    }

    [HttpGet("cart/coupons/{couponCode}")]
    public async Task<ActionResult<CartWithCouponDto>> GetCartWithCoupon(string couponCode)
    {
        return await _cartPricingQueries.GetCartWithCouponAsync(User.GetUserId(), couponCode);
    }
}
