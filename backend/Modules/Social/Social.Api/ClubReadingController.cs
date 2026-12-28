using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;
using Social.Application.ClubReading;
using Social.Application.Clubs;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs")]
[Authorize]
public sealed class ClubReadingController : ControllerBase
{
    private readonly ClubReadingQueries _readingQueries;

    public ClubReadingController(ClubReadingQueries readingQueries)
    {
        _readingQueries = readingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<ClubDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _readingQueries.GetAllAsync(page, pageSize);
    }

    [HttpGet("joined")]
    public async Task<ActionResult<PageResult<ClubDto>>> GetJoined([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _readingQueries.GetJoinedAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClubDetailsDto>> GetById(Guid id)
    {
        return await _readingQueries.GetByIdAsync(id, User.GetUserId());
    }

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<PageResult<ClubMemberDto>>> GetMembers(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _readingQueries.GetMembersAsync(id, page, pageSize);
    }
}
