using Chat.Application.ChatRooms;
using Chat.Domain.ChatRooms;
using Shared.Domain.Exceptions;

namespace Chat.Application.Moderation;

public sealed class ModerationService
{
    private readonly ChatSubjects _subjects;
    private readonly IChatRoomRepository _roomRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IChatDelivery _delivery;

    public ModerationService(
        ChatSubjects subjects,
        IChatRoomRepository roomRepository,
        IUnitOfWork unitOfWork,
        IChatDelivery delivery)
    {
        _subjects = subjects;
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
        _delivery = delivery;
    }

    public async Task MuteAsync(ChatKind kind, Guid subjectId, Guid userId, Guid mutedUserId)
    {
        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        if (room is null)
        {
            room = new ChatRoom(subject.RoomKey);
            _roomRepository.Add(room);
        }

        room.Mute(userId, mutedUserId, subject.Access);
        await _unitOfWork.SaveChangesAsync();

        await _delivery.ChatChangedAsync(subject.Access.ParticipantIds, new ChatChangedDto(subject.RoomKey));
    }

    public async Task UnmuteAsync(ChatKind kind, Guid subjectId, Guid userId, Guid mutedUserId)
    {
        var subject = await _subjects.GetAsync(kind, subjectId, userId);
        var room = await _roomRepository.GetByKeyAsync(subject.RoomKey);
        if (room is null)
        {
            throw new NotFoundException("The user is not muted.");
        }

        room.Unmute(userId, mutedUserId, subject.Access);
        await _unitOfWork.SaveChangesAsync();

        await _delivery.ChatChangedAsync(subject.Access.ParticipantIds, new ChatChangedDto(subject.RoomKey));
    }
}
