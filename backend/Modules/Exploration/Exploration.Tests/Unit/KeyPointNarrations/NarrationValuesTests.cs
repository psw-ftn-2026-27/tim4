using Exploration.Domain.KeyPointNarrations;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.KeyPointNarrations;

public class NarrationValuesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(120.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Audio_must_play_longer_than_nothing_and_at_most_two_minutes(double durationInSeconds)
    {
        var create = () => new AudioClip("/audio/prica.webm", durationInSeconds);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Audio_can_play_exactly_two_minutes()
    {
        var create = () => new AudioClip("/audio/prica.webm", 120);

        create.Should().NotThrow();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Story_text_cannot_be_blank(string text)
    {
        var create = () => new Transcript(text);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Story_text_cannot_be_longer_than_the_limit()
    {
        var create = () => new Transcript(new string('a', Transcript.MaximumLength + 1));

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0.4)]
    [InlineData(2.1)]
    [InlineData(double.NaN)]
    public void Speech_speed_must_stay_within_the_allowed_range(double speed)
    {
        var create = () => new VoiceSettings("sr-RS-Sophie", speed);

        create.Should().Throw<DomainException>();
    }
}
