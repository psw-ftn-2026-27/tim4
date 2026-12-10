using FluentAssertions;
using Games.Domain.TreasureHuntAttempts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntAttempts;

public sealed class HuntAccessTests
{
    [Fact]
    public void Paid_hunt_that_was_not_purchased_cannot_be_started()
    {
        var access = new HuntAccess(500, isPurchased: false);

        var starting = () => access.EnsureCanStart();

        starting.Should().Throw<DomainException>();
    }
}
