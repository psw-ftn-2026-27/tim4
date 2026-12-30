using FluentAssertions;
using Games.Domain.Districts;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Districts;

public sealed class DistrictTests
{
    [Fact]
    public void District_keeps_boundary_order_and_the_selected_challenges()
    {
        var boundary = Square();
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));

        var district = new District("Liman", "Izazovi na Limanu", boundary, locations.Keys.ToList(), locations);

        district.Boundary.Select(point => point.Order).Should().Equal(0, 1, 2, 3);
        district.Challenges.Select(challenge => challenge.ChallengeId).Should().BeEquivalentTo(locations.Keys);
    }

    [Fact]
    public void District_rejects_a_challenge_outside_its_boundary()
    {
        var locations = CreateLocations(new ChallengeLocation(45.23, 19.81));

        var create = () => new District("Liman", "Izazovi na Limanu", Square(), locations.Keys.ToList(), locations);

        create.Should().Throw<DomainException>().WithMessage("*počinjati unutar kvarta*");
    }

    [Fact]
    public void District_rejects_an_unpublished_challenge()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var challengeIds = locations.Keys.Append(Guid.NewGuid()).ToList();

        var create = () => new District("Liman", "Izazovi na Limanu", Square(), challengeIds, locations);

        create.Should().Throw<DomainException>().WithMessage("*mora biti objavljen*");
    }

    [Fact]
    public void District_rejects_a_boundary_that_crosses_itself()
    {
        var points = Square();
        ChallengeLocation[] crossedBoundary = [points[0], points[2], points[1], points[3]];
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));

        var create = () => new District("Liman", "Izazovi na Limanu", crossedBoundary,
            locations.Keys.ToList(), locations);

        create.Should().Throw<DomainException>().WithMessage("*ne sme seći samu sebe*");
    }

    [Fact]
    public void First_player_to_reach_the_current_score_keeps_the_district_until_overtaken()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var challenges = locations.Keys.ToArray();
        var district = new District("Liman", "Izazovi na Limanu", Square(), challenges, locations);
        var firstPlayer = Guid.NewGuid();
        var secondPlayer = Guid.NewGuid();
        var start = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);

        district.RecordCompletion(firstPlayer, challenges[0], start);
        district.RecordCompletion(secondPlayer, challenges[0], start.AddMinutes(1));
        district.OwnerId.Should().Be(firstPlayer);

        district.RecordCompletion(secondPlayer, challenges[1], start.AddMinutes(2));
        district.OwnerId.Should().Be(secondPlayer);
        district.OwnershipChanges.Select(change => change.OwnerId).Should().Equal(firstPlayer, secondPlayer);
    }

    [Fact]
    public void Recording_the_same_challenge_twice_preserves_the_first_completion()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var district = new District("Liman", "Izazovi na Limanu", Square(), locations.Keys.ToList(), locations);
        var challenge = locations.Keys.First();
        var player = Guid.NewGuid();
        var start = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);

        district.RecordCompletion(player, challenge, start);
        district.RecordCompletion(player, challenge, start.AddDays(1));

        district.Completions.Should().ContainSingle().Which.CompletedAtUtc.Should().Be(start);
        district.OwnershipChanges.Should().ContainSingle();
        district.Version.Should().Be(2);
    }

    [Fact]
    public void An_activation_on_the_first_required_day_defends_the_district_until_the_next_midnight()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var district = new District("Liman", "Izazovi na Limanu", Square(), locations.Keys.ToList(), locations);
        var player = Guid.NewGuid();
        var firstRequiredDay = new DateOnly(2026, 3, 29);
        var acquired = DistrictCalendar.StartOfDay(firstRequiredDay.AddDays(-1));
        var firstMidnight = DistrictCalendar.StartOfDay(firstRequiredDay.AddDays(1));
        var nextMidnight = DistrictCalendar.StartOfDay(firstRequiredDay.AddDays(2));

        district.RecordCompletion(player, locations.Keys.First(), acquired);
        district.RecordActivation(player, firstMidnight.AddMinutes(-1));
        district.ExpireDefense(firstMidnight);

        district.OwnerId.Should().Be(player);
        district.DefenseDueAtUtc.Should().Be(nextMidnight);

        district.ExpireDefense(nextMidnight);

        district.OwnerId.Should().BeNull();
        district.OwnershipChanges[^1].ChangedAtUtc.Should().Be(nextMidnight);
    }

    [Fact]
    public void Missing_a_required_day_transfers_ownership_to_the_first_other_player_at_the_same_score()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var district = new District("Liman", "Izazovi na Limanu", Square(), locations.Keys.ToList(), locations);
        var owner = Guid.NewGuid();
        var successor = Guid.NewGuid();
        var third = Guid.NewGuid();
        var day = new DateOnly(2026, 12, 29);
        var start = DistrictCalendar.StartOfDay(day);
        var due = DistrictCalendar.StartOfDay(day.AddDays(2));

        district.RecordCompletion(owner, locations.Keys.First(), start);
        district.RecordCompletion(successor, locations.Keys.First(), start.AddMinutes(1));
        district.RecordCompletion(third, locations.Keys.First(), start.AddMinutes(2));
        district.RecordActivation(owner, due);

        district.OwnerId.Should().Be(successor);
        district.OwnershipChanges[^1].ChangedAtUtc.Should().Be(due);
    }

    [Fact]
    public void A_vacant_district_keeps_its_claim_threshold_until_a_player_reaches_it()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var ids = locations.Keys.ToList();
        var district = new District("Liman", "Izazovi na Limanu", Square(), ids, locations);
        var owner = Guid.NewGuid();
        var explorer = Guid.NewGuid();
        var day = new DateOnly(2026, 12, 29);
        var start = DistrictCalendar.StartOfDay(day);
        var due = DistrictCalendar.StartOfDay(day.AddDays(2));

        district.RecordCompletion(owner, ids[0], start);
        district.RecordCompletion(owner, ids[1], start.AddMinutes(1));
        district.ExpireDefense(due);
        district.RecordCompletion(explorer, ids[0], due.AddMinutes(1));
        district.OwnerId.Should().BeNull();

        district.RecordCompletion(explorer, ids[1], due.AddMinutes(2));

        district.OwnerId.Should().Be(explorer);
    }

    [Fact]
    public void Participants_who_solve_a_challenge_together_count_towards_a_single_ownership_decision()
    {
        var locations = CreateLocations(new ChallengeLocation(45.25, 19.81));
        var challenge = locations.Keys.First();
        var district = new District("Liman", "Izazovi na Limanu", Square(), locations.Keys.ToList(), locations);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var when = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);

        district.RecordCompletions([first, second], challenge, when);

        district.Completions.Select(item => item.PlayerId).Should().BeEquivalentTo(new[] { first, second });
        district.OwnershipChanges.Should().ContainSingle();
    }

    private static ChallengeLocation[] Square() =>
        [new(45.24, 19.80), new(45.24, 19.82), new(45.26, 19.82), new(45.26, 19.80)];

    private static Dictionary<Guid, ChallengeLocation> CreateLocations(ChallengeLocation location) =>
        Enumerable.Range(0, 5).ToDictionary(_ => Guid.NewGuid(), _ => location);
}
