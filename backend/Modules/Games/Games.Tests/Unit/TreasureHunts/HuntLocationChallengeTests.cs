using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public sealed class HuntLocationChallengeTests
{
    [Fact]
    public void Hunt_location_challenge_without_hidden_points_cannot_be_created()
    {
        var creation = () => new HuntLocationChallenge(new ChallengeLocation(45.25, 19.85), []);

        creation.Should().Throw<DomainException>();
    }
}
