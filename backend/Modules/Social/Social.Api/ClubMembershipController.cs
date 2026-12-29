using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.ClubMembership;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs/{id:guid}/members")]
[Authorize(Roles = "explorer")]
public sealed class ClubMembershipController : ControllerBase
{
    private readonly ClubMembershipService _membershipService;

    public ClubMembershipController(ClubMembershipService membershipService)
    {
        _membershipService = membershipService;
    }

    [HttpPost]
    public async Task<ActionResult> Join(Guid id)
    {
        await _membershipService.JoinAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpDelete("mine")]
    public async Task<ActionResult> Leave(Guid id)
    {
        await _membershipService.LeaveAsync(id, User.GetUserId());
        return NoContent();
    }
}
