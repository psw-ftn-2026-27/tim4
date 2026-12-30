using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourAuthoring;
using Exploration.Domain.TourExecutions;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourAuthoring;

public class TourAuthoringQueryTests : BaseIntegrationTest
{
    public TourAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_lists_only_their_own_tours()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        tours.Should().HaveCount(TourSeed.All.Count(tour => tour.AuthorId == WellKnownUsers.Explorer));
        tours.Should().OnlyContain(tour => tour.Tour.AuthorId == WellKnownUsers.Explorer);
        tours.Should().NotContain(tour => tour.Tour.Id == TourSeed.SecondExplorersTrail.Id);
    }

    [Fact]
    public async Task Author_sees_which_of_their_tours_have_a_place_reported_as_closed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        tours!.Where(tour => tour.HasReportedPlaces).Should().ContainSingle()
            .Which.Tour.Id.Should().Be(TourSeed.PublishedKarlovciWithAlternative.Id);
    }

    [Fact]
    public async Task Author_gets_the_challenge_funnel_of_their_published_tour_computed_from_its_sessions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var tour = TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints;
        var executions = TourExecutionSeed.All.Where(execution => execution.TourId == tour.Id).ToList();
        var withChallenge = tour.KeyPoints.Where(keyPoint => keyPoint.Challenge is not null).ToList();

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/challenge-analytics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var funnel = (await response.Content.ReadFromJsonAsync<ChallengeFunnelDto>(JsonOptions))!;
        funnel.TourId.Should().Be(tour.Id);
        funnel.Steps.Select(step => step.KeyPointId).Should().Equal(withChallenge.Select(keyPoint => keyPoint.Id));
        funnel.Steps.Select(step => step.ReachedCount).Should().Equal(withChallenge.Select(keyPoint =>
            executions.Count(execution => execution.HasReached(keyPoint.Id))));
        funnel.Steps.Select(step => step.AbandonedWhileLockedCount).Should().Equal(withChallenge.Select(keyPoint =>
            executions.Count(execution => execution.Status == TourExecutionStatus.Abandoned
                && execution.HasReached(keyPoint.Id) && !execution.HasUnlocked(keyPoint.Id))));
        // The first story was unlocked without solving, so only the second key point has a rate, and it is the hardest.
        funnel.Steps.Single(step => step.IsHardest).KeyPointId.Should().Be(withChallenge[1].Id);
    }

    [Fact]
    public async Task Author_does_not_get_the_challenge_analytics_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/mine/{TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.Id}/challenge-analytics");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_get_challenge_analytics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/exploration/tours/mine/{TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.Id}/challenge-analytics");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_get_challenge_analytics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/exploration/tours/mine/{TourSeed.PublishedCityChallengesWithTwoBoundKeyPoints.Id}/challenge-analytics");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
