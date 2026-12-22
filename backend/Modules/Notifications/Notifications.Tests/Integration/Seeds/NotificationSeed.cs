using Notifications.Domain.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

internal static class NotificationSeed
{
    public static readonly Notification ExplorerReadAnnouncement = new(
        WellKnownUsers.Explorer, NotificationType.Announcement, "Dobro došli",
        "Ovde stižu obaveštenja iz svih delova platforme.", null);

    public static readonly Notification ExplorerUnreadClubInvitation = new(
        WellKnownUsers.Explorer, NotificationType.Club, "Poziv u klub",
        "Pozvani ste da se pridružite klubu.", new NotificationLink("/social"));

    public static readonly Notification ExplorerUnreadPayment = new(
        WellKnownUsers.Explorer, NotificationType.Payment, "Uplata je primljena",
        "Uplata na vaš novčanik je evidentirana.", new NotificationLink("/payment"));

    public static readonly Notification ExplorerUnreadWithoutLink = new(
        WellKnownUsers.Explorer, NotificationType.Announcement, "Održavanje platforme",
        "Platforma će biti nedostupna u nedelju ujutru.", null);

    public static readonly Notification SecondExplorerUnreadChallenge = new(
        WellKnownUsers.SecondExplorer, NotificationType.Challenge, "Nov izazov",
        "U vašoj blizini je objavljen nov izazov.", new NotificationLink("/games"));

    public static readonly Notification SecondExplorerReadPayment = new(
        WellKnownUsers.SecondExplorer, NotificationType.Payment, "Uplata je primljena",
        "Uplata na vaš novčanik je evidentirana.", new NotificationLink("/payment"));

    static NotificationSeed()
    {
        ExplorerReadAnnouncement.MarkAsRead();
        SecondExplorerReadPayment.MarkAsRead();
    }

    public static Notification[] All =>
    [
        ExplorerReadAnnouncement, ExplorerUnreadClubInvitation, ExplorerUnreadPayment, ExplorerUnreadWithoutLink,
        SecondExplorerUnreadChallenge, SecondExplorerReadPayment
    ];
}
