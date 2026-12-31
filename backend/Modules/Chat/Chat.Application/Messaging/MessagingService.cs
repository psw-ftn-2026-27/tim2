using Chat.Application.ChatMessages;
using Chat.Application.ChatRooms;
using Chat.Domain.ChatRooms;
using Shared.Domain.Exceptions;

namespace Chat.Application.Messaging;

public sealed class MessagingService
{
    private readonly ChatSubjects _subjects;
    private readonly IChatRoomRepository _roomRepository;
    private readonly IChatMessageRepository _messageRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IChatDelivery _delivery;

    public MessagingService(
        ChatSubjects subjects,
        IChatRoomRepository roomRepository,
        IChatMessageRepository messageRepository,
        IUnitOfWork unitOfWork,
        IChatDelivery delivery)
    {
        _subjects = subjects;
        _roomRepository = roomRepository;
        _messageRepository = messageRepository;
        _unitOfWork = unitOfWork;
        _delivery = delivery;
    }

    public async Task SendAsync(ChatKind kind, Guid subjectId, Guid userId, SendMessageDto dto)
    {
        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        // A room is stored with the first thing that happens in it.
        if (room is null)
        {
            room = new ChatRoom(subject.RoomKey);
            _roomRepository.Add(room);
        }

        var message = room.Write(userId, dto.Text, subject.Access, DateTime.UtcNow);
        _messageRepository.Add(message);
        await _unitOfWork.SaveChangesAsync();

        await _delivery.ChatChangedAsync(subject.Access.ParticipantIds, new ChatChangedDto(subject.RoomKey));
    }

    public async Task MarkReadAsync(ChatKind kind, Guid subjectId, Guid userId)
    {
        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        // A chat in which nothing has happened has nothing to read.
        if (room is null)
        {
            return;
        }

        room.MarkRead(userId, subject.Access, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        // Only to the reader, whose header and other tabs then count the unread messages again.
        await _delivery.ChatChangedAsync([userId], new ChatChangedDto(subject.RoomKey));
    }

    public async Task DeleteAsync(ChatKind kind, Guid subjectId, Guid userId, Guid messageId)
    {
        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        var message = await _messageRepository.GetByIdAsync(messageId);
        if (room is null || message is null)
        {
            throw new NotFoundException($"Message {messageId} does not exist.");
        }

        room.EnsureCanDelete(message, userId, subject.Access);
        _messageRepository.Remove(message);
        await _unitOfWork.SaveChangesAsync();

        await _delivery.ChatChangedAsync(subject.Access.ParticipantIds, new ChatChangedDto(subject.RoomKey));
    }
}
