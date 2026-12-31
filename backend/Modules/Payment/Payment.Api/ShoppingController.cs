using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.Shopping;
using Shared.Api;

namespace Payment.Api;

[ApiController]
[Route("api/payment/shopping")]
[Authorize(Roles = "explorer")]
public sealed class ShoppingController : ControllerBase
{
    private readonly ShoppingService _shoppingService;
    private readonly ShoppingQueries _shoppingQueries;

    public ShoppingController(ShoppingService shoppingService, ShoppingQueries shoppingQueries)
    {
        _shoppingService = shoppingService;
        _shoppingQueries = shoppingQueries;
    }

    [HttpGet("tours/{tourId:guid}")]
    public async Task<ActionResult<TourOfferDto>> GetTourOffer(Guid tourId)
    {
        return await _shoppingQueries.GetTourOfferAsync(tourId);
    }

    [HttpGet("cart")]
    public async Task<ActionResult<CartDto>> GetCart()
    {
        return await _shoppingQueries.GetCartAsync(User.GetUserId());
    }

    // The app header shows this count on every page, so its address changes only with the platform team.
    [HttpGet("cart/count")]
    public async Task<ActionResult<CartItemCountDto>> GetCartItemCount()
    {
        return await _shoppingQueries.GetCartItemCountAsync(User.GetUserId());
    }

    [HttpGet("gift-cards")]
    public async Task<ActionResult<List<UsableGiftCardDto>>> GetUsableGiftCards()
    {
        return await _shoppingQueries.GetUsableGiftCardsAsync(User.GetUserId());
    }

    [HttpPost("cart/items/{tourId:guid}")]
    public async Task<ActionResult> AddToCart(Guid tourId)
    {
        await _shoppingService.AddToCartAsync(User.GetUserId(), tourId);
        return NoContent();
    }

    // Adds several tours at once, such as a combination a budget plan recommends; all or none.
    [HttpPost("cart/items")]
    public async Task<ActionResult> AddToursToCart([FromBody] AddToursToCartDto dto)
    {
        await _shoppingService.AddToursToCartAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("cart/items/{tourId:guid}")]
    public async Task<ActionResult> RemoveFromCart(Guid tourId)
    {
        await _shoppingService.RemoveFromCartAsync(User.GetUserId(), tourId);
        return NoContent();
    }
}
