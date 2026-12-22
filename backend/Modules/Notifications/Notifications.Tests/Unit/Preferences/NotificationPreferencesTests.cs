using FluentAssertions;
using Notifications.Domain.Notifications;
using Notifications.Domain.Preferences;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Unit.Preferences;

public class NotificationPreferencesTests
{
    [Fact]
    public void New_preferences_allow_every_type()
    {
        var preferences = new NotificationPreferences(WellKnownUsers.Explorer);

        Enum.GetValues<NotificationType>().Should().OnlyContain(type => preferences.Allows(type));
    }

    [Fact]
    public void Changed_preferences_allow_only_the_types_that_are_not_turned_off_and_replace_the_earlier_set()
    {
        var preferences = new NotificationPreferences(WellKnownUsers.Explorer);
        preferences.ChangeTurnedOffTypes([NotificationType.Club, NotificationType.Payment]);

        preferences.ChangeTurnedOffTypes([NotificationType.Payment, NotificationType.Challenge]);

        preferences.Allows(NotificationType.Payment).Should().BeFalse();
        preferences.Allows(NotificationType.Challenge).Should().BeFalse();
        preferences.Allows(NotificationType.Club).Should().BeTrue();
        preferences.Allows(NotificationType.Announcement).Should().BeTrue();
    }

    [Fact]
    public void Unknown_type_cannot_be_turned_off()
    {
        var preferences = new NotificationPreferences(WellKnownUsers.Explorer);

        var change = () => preferences.ChangeTurnedOffTypes([(NotificationType)99]);

        change.Should().Throw<DomainException>();
    }
}
