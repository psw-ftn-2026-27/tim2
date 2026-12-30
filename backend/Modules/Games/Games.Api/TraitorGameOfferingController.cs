using Games.Application.TraitorGameOffering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "explorer")]
public sealed class TraitorGameOfferingController : ControllerBase
{
    private readonly TraitorGameOfferingService _offeringService;
    private readonly TraitorGameOfferingQueries _offeringQueries;

    public TraitorGameOfferingController(TraitorGameOfferingService offeringService, TraitorGameOfferingQueries offeringQueries)
    {
        _offeringService = offeringService;
        _offeringQueries = offeringQueries;
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult> Accept(Guid id)
    {
        await _offeringService.AcceptAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/decline")]
    public async Task<ActionResult> Decline(Guid id)
    {
        await _offeringService.DeclineAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/checks")]
    public async Task<ActionResult> Check(Guid id)
    {
        await _offeringService.CheckAsync(id, User.GetUserId());
        return NoContent();
    }

    // Answers without content when the player has no offer on the challenge or declined it.
    [HttpGet("offer")]
    public async Task<ActionResult<TraitorOfferDto?>> GetOffer([FromQuery] Guid challengeId)
    {
        return await _offeringQueries.GetOfferAsync(challengeId, User.GetUserId());
    }
}
