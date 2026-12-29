using CodeMap.Application.ModuleOverview;
using FluentAssertions;
using Xunit;

namespace CodeMap.Tests.Integration;

public sealed class CodeModelReaderTests
{
    [Fact]
    public void Calls_in_async_methods_and_lambdas_belong_to_the_method_the_developer_wrote()
    {
        var model = CodeMapApiFactory.SampleReader().Read();
        var changed = model.Search("SamplePurchaseReads.IsSame", null).Single();

        var impact = model.FindImpactOf([changed]).Should().ContainSingle().Subject;

        impact.ContractMethod.DisplayName.Should().Be("ISampleAccessApi.HasAccessAsync");
        var site = impact.CallSites.Should().ContainSingle().Subject;
        site.Caller.DisplayName.Should().Be("SampleBrowsing.CheckAsync");
        site.File.Should().EndWith("Samples.cs");
        site.Line.Should().BePositive();
    }

    [Fact]
    public void Members_the_compiler_writes_for_a_record_cannot_be_searched_for()
    {
        var model = CodeMapApiFactory.SampleReader().Read();

        var found = model.Search("SampleReceipt", null);

        found.Select(method => method.DisplayName).Should().Equal("SampleReceipt.constructor");
    }

    [Fact]
    public void Contract_overview_names_the_methods_of_other_modules_that_call_each_method()
    {
        var queries = new ModuleOverviewQueries(CodeMapApiFactory.SampleReader());

        var contracts = queries.GetContractCallers();

        contracts.Select(contract => contract.Method)
            .Should().Equal("ISampleTourApi.ExistsAsync", "ISampleAccessApi.HasAccessAsync");
        contracts[1].Callers.Should().ContainSingle()
            .Which.Methods.Should().Equal("SampleBrowsing.CheckAsync");
    }

    [Fact]
    public void Line_changed_inside_an_async_method_is_traced_to_its_contract()
    {
        var model = CodeMapApiFactory.SampleReader().Read();
        var method = model.Search("SamplePurchaseReads.ExistsAsync", null)
            .Single(found => found.TypeName == "SamplePurchaseReads");

        var impacts = model.FindImpact(
            [new Domain.FileChange(method.File!, $"@@ -1 +{method.FirstLine + 1},1 @@\n+        await Task.Delay(1);")]);

        impacts.Select(impact => impact.ContractMethod.DisplayName).Should().Equal("ISampleAccessApi.HasAccessAsync");
    }
}
