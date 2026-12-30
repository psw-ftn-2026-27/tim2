using Chat.Application.ChatRooms;
using Chat.Application.ConversationBrowsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Chat.Api;

[ApiController]
[Route("api/chat")]
[Authorize(Roles = "explorer")]
public sealed class ConversationBrowsingController : ControllerBase
{
    private readonly ConversationBrowsingQueries _queries;

    public ConversationBrowsingController(ConversationBrowsingQueries queries)
    {
        _queries = queries;
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<PageResult<ConversationDto>>> GetMine(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _queries.GetMineAsync(User.GetUserId(), page, pageSize);
    }

    // The header shows this count on every page.
    [HttpGet("conversations/unread-count")]
    public async Task<ActionResult<UnreadCountDto>> GetUnreadCount()
    {
        return await _queries.GetUnreadCountAsync(User.GetUserId());
    }

    [HttpGet("people")]
    public async Task<ActionResult<List<ChatUserDto>>> SearchPeople([FromQuery] string? name)
    {
        return await _queries.SearchPeopleAsync(User.GetUserId(), name);
    }
}
