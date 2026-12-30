using CodeMap.Domain;
using FluentAssertions;
using Xunit;

namespace CodeMap.Tests.Unit;

public sealed class CodeModelTests
{
    private const string PaymentFile = "backend/Modules/Payment/Reads.cs";

    private static MethodNode Method(string id, string module, bool isContract = false, params LineSpan[] spans) =>
        new(id, module, module + "Type", id, spans.Length > 0 ? PaymentFile : null, spans, isContract, false);

    private static Call CallFrom(string caller, string callee) => new(caller, callee, "Caller.cs", 1);

    [Fact]
    public void Change_deep_in_a_module_reaches_the_contract_through_an_interface()
    {
        var model = new CodeModel(
            [
                Method("api", "Payment", isContract: true), Method("queries", "Payment"), Method("port", "Payment"),
                Method("repository", "Payment"), Method("browsing", "Exploration")
            ],
            [CallFrom("queries", "port"), CallFrom("browsing", "api")],
            [new Implementation("api", "queries"), new Implementation("port", "repository")]);

        var impact = model.FindImpactOf([model.Find("repository")!]).Should().ContainSingle().Subject;

        impact.ContractMethod.Id.Should().Be("api");
        impact.Causes.Select(cause => cause.Id).Should().Equal("repository");
        impact.CallSites.Select(site => site.Caller.Id).Should().Equal("browsing");
    }

    [Fact]
    public void Contract_method_itself_affects_the_modules_that_call_it()
    {
        var model = new CodeModel(
            [Method("api", "Identity", isContract: true), Method("caller", "Payment")],
            [CallFrom("caller", "api")],
            []);

        var impact = model.FindImpactOf([model.Find("api")!]).Should().ContainSingle().Subject;

        impact.CallSites.Select(site => site.Caller.Id).Should().Equal("caller");
    }

    [Fact]
    public void Tracing_stops_at_the_first_contract_when_modules_form_a_cycle()
    {
        var model = new CodeModel(
            [
                Method("payment-api", "Payment", isContract: true), Method("payment", "Payment"),
                Method("tour-api", "Exploration", isContract: true), Method("tour", "Exploration"),
                Method("games", "Games")
            ],
            [CallFrom("tour", "payment-api"), CallFrom("payment", "tour-api"), CallFrom("games", "tour-api")],
            [new Implementation("payment-api", "payment"), new Implementation("tour-api", "tour")]);

        var impacts = model.FindImpactOf([model.Find("payment")!]);

        impacts.Select(impact => impact.ContractMethod.Id).Should().Equal("payment-api");
    }

    [Fact]
    public void Implementing_another_modules_interface_does_not_affect_its_owner()
    {
        var model = new CodeModel(
            [Method("handler-api", "Jobs", isContract: true), Method("worker", "Jobs"), Method("reminder", "Games")],
            [CallFrom("worker", "handler-api")],
            [new Implementation("handler-api", "reminder")]);

        model.FindImpactOf([model.Find("reminder")!]).Should().BeEmpty();
        model.GetContractUsage().Should().BeEmpty();
    }

    [Theory]
    [InlineData("@@ -10,3 +10,2 @@\n {\n-    if (!paid) return false;\n     return true;", true)]
    [InlineData("@@ -10,2 +10,3 @@\n {\n+    return false;\n     return true;", true)]
    [InlineData("@@ -10,2 +10,3 @@\n {\n+    // explains the next line\n+\n     return true;", false)]
    [InlineData("@@ -9,2 +9,1 @@\n     \n-    private int _count;\n {", false)]
    [InlineData("@@ -30,1 +30,2 @@\n+    return false;\n }", false)]
    public void Method_is_changed_when_a_line_of_code_inside_it_is_added_or_removed(string patch, bool changed)
    {
        var method = Method("reads", "Payment", spans: new LineSpan(10, 14));
        var change = new FileChange(PaymentFile, patch);

        change.Touches(method with { File = @"C:\work\tim4\backend\Modules\Payment\Reads.cs" }).Should().Be(changed);
    }

    [Fact]
    public void Cycle_is_a_set_of_modules_that_all_reach_each_other()
    {
        var model = new CodeModel(
            [
                Method("a-api", "A", isContract: true), Method("b-api", "B", isContract: true),
                Method("c-api", "C", isContract: true), Method("a", "A"), Method("b", "B"), Method("c", "C"),
                Method("d", "D")
            ],
            [CallFrom("a", "b-api"), CallFrom("b", "c-api"), CallFrom("c", "a-api"), CallFrom("d", "a-api")],
            []);

        model.FindCycles().Should().ContainSingle().Which.Should().Equal("A", "B", "C");
    }
}
