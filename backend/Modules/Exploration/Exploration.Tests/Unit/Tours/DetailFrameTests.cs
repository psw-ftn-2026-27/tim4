using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class DetailFrameTests
{
    [Theory]
    [InlineData(-0.1, 10, 20, 20)]
    [InlineData(10, -0.1, 20, 20)]
    [InlineData(80.1, 10, 20, 20)]
    [InlineData(10, 80.1, 20, 20)]
    public void Detail_frame_cannot_reach_past_an_edge_of_the_image(double left, double top, double width, double height)
    {
        var creation = () => new DetailFrame(left, top, width, height);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0, 10, 20, 20)]
    [InlineData(10, 0, 20, 20)]
    [InlineData(80, 10, 20, 20)]
    [InlineData(10, 80, 20, 20)]
    public void Detail_frame_can_end_exactly_at_an_edge_of_the_image(double left, double top, double width, double height)
    {
        var frame = new DetailFrame(left, top, width, height);

        frame.Should().Be(new DetailFrame(left, top, width, height));
    }
}
