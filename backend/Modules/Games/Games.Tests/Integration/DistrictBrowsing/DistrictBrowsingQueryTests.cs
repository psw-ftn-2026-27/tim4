using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DistrictBrowsing;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.DistrictBrowsing;

public sealed class DistrictBrowsingQueryTests : BaseIntegrationTest
{
    public DistrictBrowsingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData(false, "owned")]
    [InlineData(true, "other")]
    public async Task District_map_returns_boundary_and_owner_for_the_requested_day(bool historical, string status)
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var query = historical ? $"?day={DistrictSeed.HistoricalDay:yyyy-MM-dd}" : string.Empty;

        var map = await client.GetFromJsonAsync<DistrictMapDto>($"/api/games/districts{query}", JsonOptions);

        var item = map!.Districts.Should().ContainSingle(district => district.Id == DistrictSeed.Riverside.Id).Subject;
        map.MyNickname.Should().Be(DistrictParticipantSeed.Explorer.Nickname);
        item.Status.Should().Be(status);
        item.OwnerName.Should().Be(historical ? "Istraživač" : DistrictParticipantSeed.Explorer.Nickname);
        item.Boundary.Select(point => (point.Latitude, point.Longitude)).Should()
            .Equal(DistrictSeed.Riverside.Boundary.Select(point => ((double?)point.Latitude, (double?)point.Longitude)));
    }

    [Fact]
    public async Task District_details_show_rank_and_progress()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<DistrictDetailsDto>(
            $"/api/games/districts/{DistrictSeed.Riverside.Id}?weekly=true", JsonOptions);

        details!.Ranking.Items.Should().ContainSingle().Which.IsCurrentPlayer.Should().BeTrue();
        details.Ranking.Items[0].Name.Should().Be(DistrictParticipantSeed.Explorer.Nickname);
        details.Ranking.Items[0].ReachedAtUtc.Should().Be(DistrictSeed.Riverside.Completions
            .Single(completion => completion.PlayerId == WellKnownUsers.Explorer).CompletedAtUtc);
        details.WeeklyRank.Should().Be(1);
        details.Statistics.Participants.Should().Be(DistrictSeed.Riverside.Completions
            .Select(completion => completion.PlayerId).Distinct().Count());
        details.Challenges.Should().ContainSingle(challenge => challenge.Solved)
            .Which.Id.Should().Be(LocationChallengeSeed.BridgeChallenge.Id);
    }
}
