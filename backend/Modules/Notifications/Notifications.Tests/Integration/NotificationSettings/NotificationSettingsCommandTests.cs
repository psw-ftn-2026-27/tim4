using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.NotificationSettings;
using Notifications.Domain.Notifications;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSettings;

public sealed class NotificationSettingsCommandTests : BaseIntegrationTest
{
    public NotificationSettingsCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_saves_settings_for_the_first_time_and_gets_a_record_with_the_turned_off_types()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var request = new NotificationSettingsDto([NotificationType.Announcement, NotificationType.Challenge]);
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var preferencesCountBefore = arrangeContext.NotificationPreferences.Count();

        var response = await client.PutAsJsonAsync("/api/notifications/settings", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.NotificationPreferences.Count().Should().Be(preferencesCountBefore + 1);
        assertContext.NotificationPreferences.Single(stored => stored.UserId == WellKnownUsers.SecondExplorer)
            .TurnedOffTypes.Should().BeEquivalentTo([NotificationType.Announcement, NotificationType.Challenge]);
    }

    [Fact]
    public async Task User_with_settings_changes_them_and_the_set_is_replaced_in_the_same_record()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new NotificationSettingsDto([NotificationType.Payment]);
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var preferencesCountBefore = arrangeContext.NotificationPreferences.Count();

        var response = await client.PutAsJsonAsync("/api/notifications/settings", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.NotificationPreferences.Count().Should().Be(preferencesCountBefore);
        assertContext.NotificationPreferences
            .Single(stored => stored.Id == NotificationPreferencesSeed.ExplorerWithClubTurnedOff.Id)
            .TurnedOffTypes.Should().Equal(NotificationType.Payment);
    }

    [Fact]
    public async Task Unknown_type_is_refused_and_the_settings_stay_as_they_were()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new NotificationSettingsDto([(NotificationType)99]);

        var response = await client.PutAsJsonAsync("/api/notifications/settings", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.NotificationPreferences
            .Single(stored => stored.Id == NotificationPreferencesSeed.ExplorerWithClubTurnedOff.Id)
            .TurnedOffTypes.Should().Equal(NotificationType.Club);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_notification_settings()
    {
        var client = Factory.CreateClient();
        var request = new NotificationSettingsDto([NotificationType.Club]);

        var response = await client.PutAsJsonAsync("/api/notifications/settings", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
