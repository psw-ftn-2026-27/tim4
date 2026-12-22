using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.NotificationSettings;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSettings;

public sealed class NotificationSettingsQueryTests : BaseIntegrationTest
{
    public NotificationSettingsQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_reads_own_saved_turned_off_types()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var settings = await client.GetFromJsonAsync<NotificationSettingsDto>("/api/notifications/settings", JsonOptions);

        settings!.TurnedOffTypes.Should().BeEquivalentTo(NotificationPreferencesSeed.ExplorerWithClubTurnedOff.TurnedOffTypes);
    }

    [Fact]
    public async Task User_without_saved_settings_has_nothing_turned_off()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var settings = await client.GetFromJsonAsync<NotificationSettingsDto>("/api/notifications/settings", JsonOptions);

        settings!.TurnedOffTypes.Should().BeEmpty();
    }
}
