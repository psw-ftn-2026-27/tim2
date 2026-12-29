using Games.Application.PeakChallengeManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/peak-conquests")]
[Authorize(Roles = "administrator")]
public sealed class PeakChallengeManagementController : ControllerBase
{
    private readonly PeakChallengeManagementService _managementService;

    public PeakChallengeManagementController(PeakChallengeManagementService managementService)
    {
        _managementService = managementService;
    }

    [HttpPost("{conquestId:guid}/challenges")]
    public async Task<ActionResult> Add(Guid conquestId, PeakChallengeContentDto dto)
    {
        await _managementService.AddAsync(conquestId, dto);
        return NoContent();
    }

    [HttpPut("{conquestId:guid}/challenges/{challengeId:guid}")]
    public async Task<ActionResult> Update(Guid conquestId, Guid challengeId, PeakChallengeContentDto dto)
    {
        await _managementService.UpdateAsync(conquestId, challengeId, dto);
        return NoContent();
    }

    [HttpPost("{conquestId:guid}/challenges/{challengeId:guid}/move-up")]
    public async Task<ActionResult> MoveUp(Guid conquestId, Guid challengeId)
    {
        await _managementService.MoveUpAsync(conquestId, challengeId);
        return NoContent();
    }

    [HttpPost("{conquestId:guid}/challenges/{challengeId:guid}/move-down")]
    public async Task<ActionResult> MoveDown(Guid conquestId, Guid challengeId)
    {
        await _managementService.MoveDownAsync(conquestId, challengeId);
        return NoContent();
    }

    [HttpDelete("{conquestId:guid}/challenges/{challengeId:guid}")]
    public async Task<ActionResult> Remove(Guid conquestId, Guid challengeId)
    {
        await _managementService.RemoveAsync(conquestId, challengeId);
        return NoContent();
    }
}
