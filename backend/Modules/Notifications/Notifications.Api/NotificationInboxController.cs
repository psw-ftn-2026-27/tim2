using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.NotificationInbox;
using Shared.Api;
using Shared.Domain;

namespace Notifications.Api;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationInboxController : ControllerBase
{
    private readonly NotificationInboxService _inboxService;
    private readonly NotificationInboxQueries _inboxQueries;

    public NotificationInboxController(NotificationInboxService inboxService, NotificationInboxQueries inboxQueries)
    {
        _inboxService = inboxService;
        _inboxQueries = inboxQueries;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<PageResult<NotificationDto>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _inboxQueries.GetMineAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("mine/unread-count")]
    public async Task<ActionResult<UnreadNotificationCountDto>> GetUnreadCount()
    {
        return await _inboxQueries.GetUnreadCountAsync(User.GetUserId());
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult> MarkAsRead(Guid id)
    {
        await _inboxService.MarkAsReadAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("mine/read")]
    public async Task<ActionResult> MarkAllAsRead()
    {
        await _inboxService.MarkAllAsReadAsync(User.GetUserId());
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _inboxService.DeleteAsync(id, User.GetUserId());
        return NoContent();
    }
}
