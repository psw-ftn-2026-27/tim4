using System.Net;
using System.Net.Http.Json;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeyPointAuthoring;

public class KeyPointAuthoringQueryTests : BaseIntegrationTest
{
    public KeyPointAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_key_points_of_their_tour_in_order_with_their_secrets()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Select(point => point.Id).Should().Equal(tour.KeyPoints.Select(point => point.Id));
        keyPoints.Select(point => point.Secret).Should().Equal(tour.KeyPoints.Select(point => point.Secret));
    }

    [Fact]
    public async Task Explorer_cannot_see_the_key_points_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/mine/{TourSeed.DraftWithKeyPoints.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Author_sees_the_details_of_a_key_point_in_order_with_their_frames()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithFullyDetailedKeyPoint;
        var keyPoint = tour.KeyPoints[0];

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{keyPoint.Id}/details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<KeyPointWithDetailsDto>(JsonOptions))!;
        shown.ImageAddress.Should().Be(keyPoint.ImageAddress);
        shown.Details.Select(detail => detail.Id).Should().Equal(keyPoint.Details.Select(detail => detail.Id));
        shown.Details.Select(detail => (detail.Left, detail.Top, detail.Width, detail.Height)).Should().Equal(
            keyPoint.Details.Select(detail => (detail.Frame.Left, detail.Frame.Top, detail.Frame.Width, detail.Frame.Height)));
    }

    [Fact]
    public async Task Key_points_stored_before_details_existed_are_shown_without_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        RemoveStoredDetailsOfKeyPoints(tour.Id);

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Select(point => point.DetailCount).Should().AllBeEquivalentTo(0);
    }

    [Fact]
    public async Task Author_sees_which_key_points_are_secondary()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Select(point => point.IsSecondary).Should().Equal(tour.KeyPoints.Select(point => point.IsSecondary));
    }

    [Fact]
    public async Task Key_points_stored_before_marks_existed_are_shown_as_essential()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithAlternatives;
        RemoveStoredAvailabilityMarksAndAlternativesOfKeyPoints(tour.Id);

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Select(point => point.IsSecondary).Should().AllBeEquivalentTo(false);
    }

    [Fact]
    public async Task Key_point_stored_before_details_existed_is_shown_with_an_empty_list_of_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithKeyPoints;
        RemoveStoredDetailsOfKeyPoints(tour.Id);

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/details");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = (await response.Content.ReadFromJsonAsync<KeyPointWithDetailsDto>(JsonOptions))!;
        shown.Details.Should().BeEmpty();
    }

    [Fact]
    public async Task Author_is_offered_the_active_challenges_near_a_key_point_nearest_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftNearLocationChallenge;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{tour.KeyPoints[0].Id}/challenge-suggestions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var suggestions = (await response.Content.ReadFromJsonAsync<List<ChallengeSuggestionDto>>(JsonOptions))!;
        suggestions.Should().ContainSingle(suggestion => suggestion.ChallengeId == LocationChallengeSeed.SinglePointChallenge.Id)
            .Which.Should().Match<ChallengeSuggestionDto>(suggestion =>
                suggestion.Kind == ChallengeKind.LocationChallenge
                && suggestion.Name == LocationChallengeSeed.SinglePointChallenge.Name
                && suggestion.DistanceInMeters <= KeyPointChallenge.MaximumDistanceInMeters);
        suggestions.Should().NotContain(suggestion => suggestion.ChallengeId == QuizSeed.RetiredOldTownQuiz.Id);
        suggestions.Select(suggestion => suggestion.DistanceInMeters).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Author_sees_the_name_of_the_challenge_bound_to_a_key_point_and_that_it_is_still_available()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithBoundLocationChallenge;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var keyPoints = (await response.Content.ReadFromJsonAsync<List<KeyPointDto>>(JsonOptions))!;
        keyPoints.Single(point => point.Id == tour.KeyPoints[0].Id).Challenge.Should().Be(new KeyPointChallengeDto(
            ChallengeKind.LocationChallenge, LocationChallengeSeed.SinglePointChallenge.Id, LocationChallengeSeed.SinglePointChallenge.Name, true));
        keyPoints.Single(point => point.Id == tour.KeyPoints[1].Id).Challenge.Should().BeNull();
    }

    [Fact]
    public async Task Challenge_bound_to_another_key_point_of_the_tour_is_not_offered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.DraftWithBoundLocationChallenge;

        var response = await client.GetAsync($"/api/exploration/tours/mine/{tour.Id}/key-points/{tour.KeyPoints[1].Id}/challenge-suggestions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var suggestions = (await response.Content.ReadFromJsonAsync<List<ChallengeSuggestionDto>>(JsonOptions))!;
        suggestions.Should().NotContain(suggestion => suggestion.ChallengeId == LocationChallengeSeed.SinglePointChallenge.Id);
    }
}
