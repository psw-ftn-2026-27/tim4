using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Domain.Notifications;

// One notification a module sent to one user. RecipientId is a plain user ID; the sending
// module is responsible for it belonging to an existing user.
public sealed class Notification : AggregateRoot
{
    public Guid RecipientId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; }
    public string Text { get; private set; }
    public NotificationLink? Link { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool IsRead { get; private set; }

    private Notification()
    {
        Title = null!;
        Text = null!;
    }

    public Notification(Guid recipientId, NotificationType type, string title, string text, NotificationLink? link)
        : base(Guid.NewGuid())
    {
        if (recipientId == Guid.Empty)
        {
            throw new DomainException("Notifikacija mora imati primaoca.");
        }
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Notifikacija mora imati naslov.");
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("Notifikacija mora imati tekst.");
        }

        RecipientId = recipientId;
        Type = type;
        Title = title;
        Text = text;
        Link = link;
        CreatedAt = DateTime.UtcNow;
        IsRead = false;
    }

    // Marking an already read notification again is not an error.
    public void MarkAsRead()
    {
        IsRead = true;
    }
}
