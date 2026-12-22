using Notifications.Domain.Notifications;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Domain.Preferences;

// One user's notification settings. UserId is a plain user ID; there is one record per user.
// It holds the turned-off types, not the turned-on ones, so a type the platform adds later is
// turned on without any change.
public sealed class NotificationPreferences : AggregateRoot
{
    public Guid UserId { get; private set; }
    public List<NotificationType> TurnedOffTypes { get; private set; }

    private NotificationPreferences()
    {
        TurnedOffTypes = null!;
    }

    // The default settings: nothing is turned off, so every type is allowed.
    public NotificationPreferences(Guid userId)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        TurnedOffTypes = [];
    }

    // Replaces the whole set. Notifications that already arrived are not touched.
    public void ChangeTurnedOffTypes(List<NotificationType> types)
    {
        if (types.Any(type => !Enum.IsDefined(type)))
        {
            throw new DomainException("Nepoznat tip notifikacije.");
        }

        TurnedOffTypes = types.Distinct().ToList();
    }

    public bool Allows(NotificationType type)
    {
        return !TurnedOffTypes.Contains(type);
    }
}
