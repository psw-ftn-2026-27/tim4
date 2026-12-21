using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Payment.Infrastructure.Persistence;

internal sealed class PaymentModuleInitializer : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly bool _seedDemoData;

    public PaymentModuleInitializer(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _seedDemoData = bool.TryParse(configuration["SeedDemoData"], out var seedDemoData) && seedDemoData;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        await dbContext.Database.MigrateAsync();
        if (_seedDemoData && !await dbContext.RefundRequests.AnyAsync())
        {
            await RefundDevelopmentSeed.SeedAsync(dbContext,
                scope.ServiceProvider.GetRequiredService<Identity.Contracts.IIdentityApi>());
            await RefundScenariosDevelopmentSeed.SeedAsync(dbContext,
                scope.ServiceProvider.GetRequiredService<Identity.Contracts.IIdentityApi>());
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
