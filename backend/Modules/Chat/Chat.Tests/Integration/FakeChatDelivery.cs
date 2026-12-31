using Chat.Application.ChatRooms;

namespace Chat.Tests.Integration;

// Live delivery goes out of the process to a browser and has no test instance, so tests record what was handed to it.
public sealed class FakeChatDelivery : IChatDelivery
{
    private readonly List<(IReadOnlyList<Guid> UserIds, ChatChangedDto Chat)> _deliveries = [];

    public IReadOnlyList<(IReadOnlyList<Guid> UserIds, ChatChangedDto Chat)> Deliveries => _deliveries;

    public Task ChatChangedAsync(IReadOnlyList<Guid> userIds, ChatChangedDto chat)
    {
        _deliveries.Add((userIds, chat));
        return Task.CompletedTask;
    }
}
