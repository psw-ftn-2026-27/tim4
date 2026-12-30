using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Payment.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration;

public sealed class ExplorationApiFactory : ExplorerApiFactory
{
    // Audio written by tests goes to a temporary folder, never to the development audio folder.
    private readonly string _audioFolder = Path.Combine(Path.GetTempPath(), "explorer-test-audio", "exploration");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Exploration:AudioFolder", _audioFolder);
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<ExplorationApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly ExplorationApiFactory Factory;

    protected BaseIntegrationTest(ExplorationApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All);
        Factory.Reseed<PaymentDbContext>([.. TourProductSeed.All, .. TourDiscountSeed.All, .. TourPurchaseSeed.All]);
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, .. KeyPointChallengeAttemptSeed.All]);
    }

    // Key points stored before details existed have no Details in their JSON. The domain
    // always writes the list, so such a key point can only be made by changing the stored row.
    protected void RemoveStoredDetailsOfKeyPoints(Guid tourId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.Database.ExecuteSql($@"
            UPDATE exploration.""Tours""
            SET ""KeyPoints"" = (
                SELECT jsonb_agg(point - 'Details' ORDER BY position)
                FROM jsonb_array_elements(""KeyPoints"") WITH ORDINALITY AS points(point, position))
            WHERE ""Id"" = {tourId}");
    }

    // Key points stored before availability, marks, and alternatives existed have none of them in
    // their JSON. The domain always writes them, so such a key point can only be made by changing
    // the stored row.
    protected void RemoveStoredAvailabilityMarksAndAlternativesOfKeyPoints(Guid tourId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.Database.ExecuteSql($@"
            UPDATE exploration.""Tours""
            SET ""KeyPoints"" = (
                SELECT jsonb_agg(point - 'Availability' - 'IsSecondary' - 'Alternatives' ORDER BY position)
                FROM jsonb_array_elements(""KeyPoints"") WITH ORDINALITY AS points(point, position))
            WHERE ""Id"" = {tourId}");
    }

    // Sessions stored before details could be found have no FoundDetails column value. The domain
    // always writes the list, so such a session can only be made by changing the stored row.
    protected void RemoveStoredFoundDetailsOfExecution(Guid executionId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.Database.ExecuteSql($@"
            UPDATE exploration.""TourExecutions""
            SET ""FoundDetails"" = NULL
            WHERE ""Id"" = {executionId}");
    }

    // Sessions stored before plans existed have no value in the columns of the plan and its changes. The
    // domain always writes the lists, so such a session can only be made by changing the stored row.
    protected void RemoveStoredPlanOfExecution(Guid executionId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.Database.ExecuteSql($@"
            UPDATE exploration.""TourExecutions""
            SET ""Plan"" = NULL, ""ClosedPlaces"" = NULL, ""DeclinedChanges"" = NULL
            WHERE ""Id"" = {executionId}");
    }

    // Sessions stored before stories could be heard have no ListenedNarrations column value. The
    // domain always writes the list, so such a session can only be made by changing the stored row.
    protected void RemoveStoredListenedNarrationsOfExecution(Guid executionId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.Database.ExecuteSql($@"
            UPDATE exploration.""TourExecutions""
            SET ""ListenedNarrations"" = NULL
            WHERE ""Id"" = {executionId}");
    }

    // Sessions stored before the path was recorded have no WalkedPositions column value. The domain
    // always writes the list, so such a session can only be made by changing the stored row.
    protected void RemoveStoredWalkedPositionsOfExecution(Guid executionId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.Database.ExecuteSql($@"
            UPDATE exploration.""TourExecutions""
            SET ""WalkedPositions"" = NULL
            WHERE ""Id"" = {executionId}");
    }
}
