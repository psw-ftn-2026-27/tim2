using Games.Application.RegistrationViewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/peak-conquest-registrations")]
[Authorize(Roles = "explorer")]
public sealed class RegistrationViewingController : ControllerBase
{
    private readonly RegistrationViewingQueries _registrationQueries;

    public RegistrationViewingController(RegistrationViewingQueries registrationQueries)
    {
        _registrationQueries = registrationQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<RegistrationSummaryDto>>> GetRegistrations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _registrationQueries.GetRegistrationsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RegistrationDto>> GetRegistration(Guid id)
    {
        return await _registrationQueries.GetRegistrationAsync(id, User.GetUserId());
    }
}
