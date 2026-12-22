using FluentAssertions;
using Games.Domain.Experience;
using Xunit;

namespace Games.Tests.Unit.Experience;

public sealed class TitleProgressTests
{
    [Theory]
    [InlineData(0, PlayerTitle.Beginner, PlayerTitle.Explorer)]
    [InlineData(249, PlayerTitle.Beginner, PlayerTitle.Explorer)]
    [InlineData(250, PlayerTitle.Explorer, PlayerTitle.Adventurer)]
    [InlineData(750, PlayerTitle.Adventurer, PlayerTitle.Champion)]
    [InlineData(1500, PlayerTitle.Champion, null)]
    public void Total_xp_determines_the_current_and_next_titles(int xp, PlayerTitle current, PlayerTitle? next)
    {
        var titles = TitleProgress.FromAwards([(xp, DateTime.UtcNow)]);

        titles.CurrentTitle.Should().Be(current);
        titles.NextTitle.Should().Be(next);
    }

    [Fact]
    public void A_single_award_can_reach_multiple_titles_on_the_same_date()
    {
        var firstAward = new DateTime(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);
        var secondAward = firstAward.AddDays(1);

        var titles = TitleProgress.FromAwards([(250, firstAward), (1250, secondAward)]);

        titles.History.Should().Equal(
            (PlayerTitle.Explorer, firstAward), (PlayerTitle.Adventurer, secondAward), (PlayerTitle.Champion, secondAward));
    }
}
