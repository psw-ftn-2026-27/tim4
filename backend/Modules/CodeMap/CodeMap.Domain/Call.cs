namespace CodeMap.Domain;

public sealed record Call(string CallerId, string CalleeId, string? File, int Line);

// The method with ImplementationId runs when the method with DeclarationId is called:
// an interface method and its implementation, or a virtual method and its override.
public sealed record Implementation(string DeclarationId, string ImplementationId);
