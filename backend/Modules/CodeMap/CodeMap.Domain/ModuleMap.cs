namespace CodeMap.Domain;

// An arrow of the module map: From calls at least one method of To's contract.
public sealed record ModuleLink(string From, string To, int CallCount, IReadOnlyList<MethodNode> Methods);

public sealed record ContractUsage(MethodNode ContractMethod, int CallCount, IReadOnlyList<string> CallerModules);
