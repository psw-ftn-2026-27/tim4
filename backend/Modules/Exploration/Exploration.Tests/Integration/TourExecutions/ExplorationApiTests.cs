using Exploration.Contracts;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecutions;

public class ExplorationApiTests : BaseIntegrationTest
{
    public ExplorationApiTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_tour_in_progress_counts_as_started()
    {
        using var scope = Factory.Services.CreateScope();
        var exploration = scope.ServiceProvider.GetRequiredService<IExplorationApi>();
        var execution = TourExecutionSeed.ExplorersVineyardsByBicycleWithFirstKeyPointReached;

        var started = await exploration.HasEverStartedTourAsync(execution.TouristId, execution.TourId);

        started.Should().BeTrue();
    }

    [Fact]
    public async Task A_completed_tour_counts_as_started()
    {
        using var scope = Factory.Services.CreateScope();
        var exploration = scope.ServiceProvider.GetRequiredService<IExplorationApi>();
        var execution = TourExecutionSeed.SecondExplorersMonasteriesCompleted;

        var started = await exploration.HasEverStartedTourAsync(execution.TouristId, execution.TourId);

        started.Should().BeTrue();
    }

    [Fact]
    public async Task A_tour_that_was_only_abandoned_counts_as_started()
    {
        using var scope = Factory.Services.CreateScope();
        var exploration = scope.ServiceProvider.GetRequiredService<IExplorationApi>();
        var execution = TourExecutionSeed.ExplorersCityChallengesAbandonedWithFirstStoryUnlockedAndSecondLocked;

        var started = await exploration.HasEverStartedTourAsync(execution.TouristId, execution.TourId);

        started.Should().BeTrue();
    }

    [Fact]
    public async Task A_tour_started_only_by_another_tourist_is_not_started()
    {
        using var scope = Factory.Services.CreateScope();
        var exploration = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var started = await exploration.HasEverStartedTourAsync(
            WellKnownUsers.SecondExplorer, TourSeed.PublishedVineyardsByBicycleEasy.Id);

        started.Should().BeFalse();
    }
}
