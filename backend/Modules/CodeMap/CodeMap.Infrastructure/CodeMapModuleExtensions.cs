using CodeMap.Application;
using CodeMap.Application.ChangeImpact;
using CodeMap.Application.ModuleOverview;
using Microsoft.Extensions.DependencyInjection;

namespace CodeMap.Infrastructure;

public static class CodeMapModuleExtensions
{
    // The module has no database: the running application's own assemblies are its data.
    public static IServiceCollection AddCodeMapModule(this IServiceCollection services) =>
        services.AddCodeMapModule(AppContext.BaseDirectory);

    public static IServiceCollection AddCodeMapModule(this IServiceCollection services, string assemblyFolder)
    {
        services.AddSingleton<ICodeModelReader>(
            new CecilCodeModelReader(() => CecilCodeModelReader.ModuleAssemblies(assemblyFolder)));
        services.AddScoped<ChangeImpactQueries>();
        services.AddScoped<ModuleOverviewQueries>();

        return services;
    }
}
