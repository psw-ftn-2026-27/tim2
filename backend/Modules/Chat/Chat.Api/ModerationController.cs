using Chat.Application.ChatRooms;
using Chat.Application.Moderation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Chat.Api;

[ApiController]
[Route("api/chat/{kind}/{subjectId:guid}/muted")]
[Authorize(Roles = "explorer")]
public sealed class ModerationController : ControllerBase
{
    private readonly ModerationService _moderationService;

    public ModerationController(ModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    [HttpPost("{mutedUserId:guid}")]
    public async Task<ActionResult> Mute(ChatKind kind, Guid subjectId, Guid mutedUserId)
    {
        await _moderationService.MuteAsync(kind, subjectId, User.GetUserId(), mutedUserId);
        return NoContent();
    }

    [HttpDelete("{mutedUserId:guid}")]
    public async Task<ActionResult> Unmute(ChatKind kind, Guid subjectId, Guid mutedUserId)
    {
        await _moderationService.UnmuteAsync(kind, subjectId, User.GetUserId(), mutedUserId);
        return NoContent();
    }
}
