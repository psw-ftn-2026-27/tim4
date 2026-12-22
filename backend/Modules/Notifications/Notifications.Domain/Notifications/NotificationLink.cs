using Shared.Domain.Exceptions;

namespace Notifications.Domain.Notifications;

// A path inside the application, such as /exploration/tours/{id}. An outside address is
// refused, so a click on a notification never leaves the platform.
public sealed record NotificationLink
{
    public string Value { get; private init; }

    private NotificationLink()
    {
        Value = null!;
    }

    public NotificationLink(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith('/') || value.StartsWith("//"))
        {
            throw new DomainException("Putanja notifikacije mora biti putanja unutar aplikacije, koja počinje sa /.");
        }

        Value = value;
    }
}
