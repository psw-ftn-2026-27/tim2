using Games.Application.TraitorGameVoting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "explorer")]
public sealed class TraitorGameVotingController : ControllerBase
{
    private readonly TraitorGameVotingService _votingService;
    private readonly TraitorGameVotingQueries _votingQueries;

    public TraitorGameVotingController(TraitorGameVotingService votingService, TraitorGameVotingQueries votingQueries)
    {
        _votingService = votingService;
        _votingQueries = votingQueries;
    }

    [HttpPost("{id:guid}/votes")]
    public async Task<ActionResult> CastVote(Guid id, CastTraitorVoteDto dto)
    {
        await _votingService.CastVoteAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    // Not "checks", which is already the check of the offer.
    [HttpPost("{id:guid}/voting-checks")]
    public async Task<ActionResult> CheckVoting(Guid id)
    {
        await _votingService.CheckVotingAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpGet("{id:guid}/reveal")]
    public async Task<ActionResult<TraitorRevealDto>> GetReveal(Guid id)
    {
        return await _votingQueries.GetRevealAsync(id, User.GetUserId());
    }
}
