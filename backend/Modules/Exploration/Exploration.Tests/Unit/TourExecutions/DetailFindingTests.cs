using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class DetailFindingTests
{
    [Fact]
    public void Detail_that_does_not_belong_to_the_key_point_of_the_tour_is_rejected()
    {
        var tour = CreateTour();
        var execution = new TourExecution(tour.Id, Guid.NewGuid(), new Location(45.24, 19.84), DateTime.UtcNow.AddHours(-1));
        execution.ReachKeyPoint(tour.KeyPoints[0].Id, null, false, DateTime.UtcNow);
        var detailOfAnotherKeyPoint = tour.KeyPoints[1].Details[0].Id;

        var find = () => new DetailFinding().Find(tour, execution, tour.KeyPoints[0].Id, detailOfAnotherKeyPoint, DateTime.UtcNow);

        find.Should().Throw<DomainException>();
        execution.FoundDetails.Should().BeEmpty();
    }

    private static Tour CreateTour()
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja", new string('a', 100), TourDifficulty.Easy, ["grad"], new RecommendedGroupSize(1, 10));
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint(new KeyPoint("Prva", "Prva tačka.", "/images/prva.jpg", null, new Location(45.25, 19.85), true), 0);
        tour.AddKeyPoint(new KeyPoint("Druga", "Druga tačka.", "/images/druga.jpg", null, new Location(45.26, 19.86), true), 1);
        tour.AddKeyPointDetail(tour.KeyPoints[0].Id, "Kapija", "Kapija je stara dva veka.", new DetailFrame(10, 10, 20, 20));
        tour.AddKeyPointDetail(tour.KeyPoints[1].Id, "Zvono", "Zvono je izliveno u Pešti.", new DetailFrame(40, 40, 20, 20));
        tour.Publish(new TourPricing(TourPricingType.Free, null), []);
        return tour;
    }
}
