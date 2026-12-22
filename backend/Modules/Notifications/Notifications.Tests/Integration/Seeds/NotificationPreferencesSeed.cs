using Notifications.Domain.Notifications;
using Notifications.Domain.Preferences;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

// The recipient of the existing sending tests (SecondExplorer) deliberately has no settings, so
// those tests keep showing that without a record every type arrives.
internal static class NotificationPreferencesSeed
{
    public static readonly NotificationPreferences ExplorerWithClubTurnedOff = new(WellKnownUsers.Explorer);

    static NotificationPreferencesSeed()
    {
        ExplorerWithClubTurnedOff.ChangeTurnedOffTypes([NotificationType.Club]);
    }

    public static NotificationPreferences[] All => [ExplorerWithClubTurnedOff];
}
