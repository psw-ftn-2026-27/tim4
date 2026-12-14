using Microsoft.Extensions.DependencyInjection;
using Notifications.Application.NotificationSending;

namespace Notifications.Api;

public static class NotificationsApiExtensions
{
    public static IMvcBuilder AddNotificationsControllers(this IMvcBuilder mvc)
    {
        // The live-delivery adapter names ASP.NET types, so it is registered here and not in Infrastructure.
        mvc.Services.AddScoped<ILiveNotifications, HubLiveNotifications>();
        return mvc.AddApplicationPart(typeof(NotificationsApiExtensions).Assembly);
    }
}
