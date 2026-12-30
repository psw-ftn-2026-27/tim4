namespace CodeMap.Domain;

// A contract method whose behaviour may have changed: the changed methods that lead to it
// and the places in other modules that call it.
public sealed record ContractImpact(
    MethodNode ContractMethod,
    IReadOnlyList<MethodNode> Causes,
    IReadOnlyList<CallSite> CallSites);

public sealed record CallSite(MethodNode Caller, string? File, int Line);
