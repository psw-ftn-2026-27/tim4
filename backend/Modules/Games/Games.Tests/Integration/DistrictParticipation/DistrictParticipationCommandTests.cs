using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.DistrictParticipation;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.DistrictParticipation;

public sealed class DistrictParticipationCommandTests : BaseIntegrationTest
{
    private const string Address = "/api/games/districts/me/nickname";

    public DistrictParticipationCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_can_set_a_nickname()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        using var response = await client.PutAsJsonAsync(Address, new SetDistrictNicknameDto("  Kej šetač  "));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.DistrictParticipants.Should().ContainSingle(item => item.UserId == WellKnownUsers.SecondExplorer)
            .Which.Nickname.Should().Be("Kej šetač");
    }

    [Fact]
    public async Task Explorer_can_change_their_existing_nickname()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PutAsJsonAsync(Address, new SetDistrictNicknameDto("Štrand 021"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var participant = context.DistrictParticipants.Single(item => item.Id == DistrictParticipantSeed.Explorer.Id);
        participant.Nickname.Should().Be("Štrand 021");
    }

    [Fact]
    public async Task An_email_address_is_rejected_as_a_public_nickname()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        using var response = await client.PutAsJsonAsync(Address, new SetDistrictNicknameDto("ime@example.test"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        var participant = context.DistrictParticipants.Single(item => item.Id == DistrictParticipantSeed.Explorer.Id);
        participant.Nickname.Should().Be(DistrictParticipantSeed.Explorer.Nickname);
    }
}
