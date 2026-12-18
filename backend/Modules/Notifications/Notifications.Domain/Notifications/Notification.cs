using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Domain.Notifications;

public sealed class Notification : AggregateRoot
{
    public Guid RecipientId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; }
    public string Text { get; private set; }
    public string? Link { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool IsRead { get; private set; }

    private Notification()
    {
        Title = null!;
        Text = null!;
    }

    public Notification(Guid recipientId, NotificationType type, string title, string text, string? link, DateTime now)
        : base(Guid.NewGuid())
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException($"Notification type {type} does not exist.");
        }
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A notification requires a title.");
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("A notification requires a text.");
        }
        if (link is not null && !link.StartsWith('/'))
        {
            throw new DomainException("A notification link must be an address within the application, starting with '/'.");
        }

        RecipientId = recipientId;
        Type = type;
        Title = title;
        Text = text;
        Link = link;
        CreatedAt = now;
        IsRead = false;
    }

    public void MarkAsRead(Guid userId)
    {
        EnsureOwnedBy(userId);

        IsRead = true;
    }

    public void EnsureOwnedBy(Guid userId)
    {
        if (RecipientId != userId)
        {
            throw new NotFoundException($"Notification {Id} does not exist.");
        }
    }
}
