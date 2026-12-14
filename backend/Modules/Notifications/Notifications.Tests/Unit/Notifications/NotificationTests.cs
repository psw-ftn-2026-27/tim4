using FluentAssertions;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Unit.Notifications;

public class NotificationTests
{
    private static Notification CreateNotification() =>
        new(WellKnownUsers.Explorer, NotificationType.Club, "Poziv u klub", "Pozvani ste da se pridružite klubu.",
            new NotificationLink("/social"));

    [Fact]
    public void New_notification_is_unread_and_carries_its_creation_time()
    {
        var notification = CreateNotification();

        notification.IsRead.Should().BeFalse();
        notification.RecipientId.Should().Be(WellKnownUsers.Explorer);
        notification.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Notification_without_a_recipient_is_refused()
    {
        var creation = () => new Notification(Guid.Empty, NotificationType.Club, "Poziv u klub",
            "Pozvani ste da se pridružite klubu.", null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Notification_without_a_title_is_refused(string title)
    {
        var creation = () => new Notification(WellKnownUsers.Explorer, NotificationType.Club, title,
            "Pozvani ste da se pridružite klubu.", null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Notification_without_a_text_is_refused(string text)
    {
        var creation = () => new Notification(WellKnownUsers.Explorer, NotificationType.Club, "Poziv u klub",
            text, null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("social/clubs")]
    [InlineData("https://example.com/social")]
    [InlineData("//example.com/social")]
    [InlineData("")]
    public void Link_that_is_not_a_path_inside_the_application_is_refused(string value)
    {
        var creation = () => new NotificationLink(value);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Path_inside_the_application_is_a_valid_link()
    {
        var link = new NotificationLink("/social/clubs/1");

        link.Value.Should().Be("/social/clubs/1");
    }

    [Fact]
    public void Already_read_notification_is_marked_as_read_again_without_an_error()
    {
        var notification = CreateNotification();
        notification.MarkAsRead();

        notification.MarkAsRead();

        notification.IsRead.Should().BeTrue();
    }
}
