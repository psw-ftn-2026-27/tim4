using System.Net;
using System.Net.Http.Json;
using CodeMap.Application.ChangeImpact;
using CodeMap.Application.ModuleOverview;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace CodeMap.Tests.Integration;

public sealed class CodeMapQueryTests : BaseIntegrationTest
{
    public CodeMapQueryTests(CodeMapApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_finds_a_method_and_sees_who_is_affected_by_changing_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var page = await client.GetFromJsonAsync<PageResult<MethodDto>>(
            "/api/code-map/methods?text=purchasereads.issame&module=Payment");
        var method = page!.Items.Should().ContainSingle().Subject;
        var result = await client.GetFromJsonAsync<MethodImpactDto>(
            $"/api/code-map/methods/impact?method={Uri.EscapeDataString(method.Id)}");

        var impact = result!.Impacts.Should().ContainSingle().Subject;
        impact.ContractMethod.Should().Be("ISampleAccessApi.HasAccessAsync");
        var site = impact.CallSites.Should().ContainSingle().Subject;
        site.Module.Should().Be("Exploration");

        // The caller can be opened in turn.
        var next = await client.GetFromJsonAsync<MethodImpactDto>(
            $"/api/code-map/methods/impact?method={Uri.EscapeDataString(site.MethodId)}");
        next!.Method.Name.Should().Be("SampleBrowsing.CheckAsync");
    }

    [Fact]
    public async Task Administrator_sees_the_arrows_unused_methods_and_cycles_of_the_modules()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var map = await client.GetFromJsonAsync<ModuleMapDto>("/api/code-map/modules");

        map!.Links.Select(link => (link.From, link.To))
            .Should().Equal(("Exploration", "Payment"), ("Payment", "Exploration"));
        map.Unused.Select(usage => usage.Method.Name).Should().Equal("ISampleAccessApi.CountUnusedAsync");
        map.Cycles.Should().ContainSingle().Which.Should().Equal("Exploration", "Payment");
    }

    [Fact]
    public async Task Method_that_does_not_exist_has_no_impact_page()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/code-map/methods/impact?method=unknown");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/api/code-map/methods")]
    [InlineData("/api/code-map/methods/impact?method=unknown")]
    [InlineData("/api/code-map/modules")]
    public async Task Explorer_cannot_see_the_code_map(string address)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(address);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
