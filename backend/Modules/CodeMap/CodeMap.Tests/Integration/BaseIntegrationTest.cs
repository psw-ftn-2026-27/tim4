using CodeMap.Application;
using CodeMap.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace CodeMap.Tests.Integration;

// The host reads the samples in this assembly instead of the real modules.
public sealed class CodeMapApiFactory : ExplorerApiFactory
{
    internal static CecilCodeModelReader SampleReader() =>
        new(() => [typeof(CodeMapApiFactory).Assembly.Location], "CodeMap.Tests.Samples");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<ICodeModelReader>(SampleReader()));
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<CodeMapApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected readonly CodeMapApiFactory Factory;

    protected BaseIntegrationTest(CodeMapApiFactory factory)
    {
        Factory = factory;
    }
}
