using Chat.Application.ChatMessages;
using Chat.Application.ChatRooms;
using Chat.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Chat.Api;

[ApiController]
[Route("api/chat/{kind}/{subjectId:guid}")]
[Authorize(Roles = "explorer")]
public sealed class MessagingController : ControllerBase
{
    private readonly MessagingService _messagingService;
    private readonly MessagingQueries _messagingQueries;

    public MessagingController(MessagingService messagingService, MessagingQueries messagingQueries)
    {
        _messagingService = messagingService;
        _messagingQueries = messagingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<ChatDto>> GetChat(ChatKind kind, Guid subjectId)
    {
        return await _messagingQueries.GetChatAsync(kind, subjectId, User.GetUserId());
    }

    [HttpGet("messages")]
    public async Task<ActionResult<PageResult<ChatMessageDto>>> GetMessages(
        ChatKind kind, Guid subjectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        return await _messagingQueries.GetMessagesAsync(kind, subjectId, User.GetUserId(), page, pageSize);
    }

    [HttpPost("messages")]
    public async Task<ActionResult> Send(ChatKind kind, Guid subjectId, SendMessageDto dto)
    {
        await _messagingService.SendAsync(kind, subjectId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("read")]
    public async Task<ActionResult> MarkRead(ChatKind kind, Guid subjectId)
    {
        await _messagingService.MarkReadAsync(kind, subjectId, User.GetUserId());
        return NoContent();
    }

    [HttpDelete("messages/{messageId:guid}")]
    public async Task<ActionResult> Delete(ChatKind kind, Guid subjectId, Guid messageId)
    {
        await _messagingService.DeleteAsync(kind, subjectId, User.GetUserId(), messageId);
        return NoContent();
    }
}
