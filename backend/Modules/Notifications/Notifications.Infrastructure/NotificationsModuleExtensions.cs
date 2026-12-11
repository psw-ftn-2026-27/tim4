using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application;
using Notifications.Application.MyNotifications;
using Notifications.Application.Notifications;
using Notifications.Application.NotificationSending;
using Notifications.Contracts;
using Notifications.Infrastructure.Persistence;
using Notifications.Infrastructure.Persistence.Notifications;
using Shared.Infrastructure;

namespace Notifications.Infrastructure;

public static class NotificationsModuleExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<NotificationsDbContext>(configuration, "notifications");
        services.AddHostedService<NotificationsModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<NotificationsMapperProfile>());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<NotificationsDbContext>());
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationReadRepository, NotificationReadRepository>();

        services.AddScoped<INotificationsApi, NotificationSendingService>();
        services.AddScoped<MyNotificationsService>();
        services.AddScoped<MyNotificationsQueries>();

        return services;
    }
}
