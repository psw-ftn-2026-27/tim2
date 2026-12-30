using Games.Application.ClubRegistration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/peak-conquest-registrations")]
[Authorize(Roles = "explorer")]
public sealed class ClubRegistrationController : ControllerBase
{
    private readonly ClubRegistrationService _registrationService;
    private readonly ClubRegistrationQueries _registrationQueries;

    public ClubRegistrationController(ClubRegistrationService registrationService, ClubRegistrationQueries registrationQueries)
    {
        _registrationService = registrationService;
        _registrationQueries = registrationQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Register(RegisterClubDto dto)
    {
        return await _registrationService.RegisterAsync(User.GetUserId(), dto);
    }

    [HttpPost("{id:guid}/withdraw")]
    public async Task<ActionResult> Withdraw(Guid id, WithdrawRegistrationDto dto)
    {
        await _registrationService.WithdrawAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpGet("clubs")]
    public async Task<ActionResult<List<OwnedClubDto>>> GetOwnedClubs()
    {
        return await _registrationQueries.GetOwnedClubsAsync(User.GetUserId());
    }

    [HttpGet("clubs/{clubId:guid}")]
    public async Task<ActionResult<ClubForRegistrationDto>> GetClubForRegistration(Guid clubId, [FromQuery] Guid conquestId)
    {
        return await _registrationQueries.GetClubForRegistrationAsync(conquestId, clubId, User.GetUserId());
    }
}
