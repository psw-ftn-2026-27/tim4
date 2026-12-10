using System.Text.Json;
using System.Text.Json.Serialization;
using Mail.Application.MailSending;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Mail.Tests.Integration;

// The mail server has no test instance, so the tests replace the SMTP transport with a recording double.
public sealed class MailApiFactory : ExplorerApiFactory
{
    public RecordingMailTransport MailTransport { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<IMailTransport>(MailTransport));
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<MailApiFactory>;

// Mail stores nothing of its own, so there is no module seed to restore before a test.
[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly MailApiFactory Factory;

    protected BaseIntegrationTest(MailApiFactory factory)
    {
        Factory = factory;
    }
}
