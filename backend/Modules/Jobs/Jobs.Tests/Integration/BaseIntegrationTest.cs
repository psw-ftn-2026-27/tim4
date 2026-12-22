using System.Text.Json;
using System.Text.Json.Serialization;
using Jobs.Infrastructure.Persistence;
using Jobs.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Jobs.Tests.Integration;

public sealed class JobsApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<JobsApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly JobsApiFactory Factory;

    protected BaseIntegrationTest(JobsApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<JobsDbContext>(JobsSeed.All);
    }
}
