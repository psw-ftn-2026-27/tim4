namespace CodeMap.Domain;

// One method the developer wrote. Code the compiler moved out of it (async, lambdas) belongs to it.
// Spans are the lines the method occupies; a constructor has several, because field initializers
// lie apart from its body.
public sealed record MethodNode(
    string Id,
    string Module,
    string TypeName,
    string Name,
    string? File,
    IReadOnlyList<LineSpan> Spans,
    bool IsContract,
    bool IsGenerated)
{
    public string DisplayName => $"{TypeName}.{Name}";

    public int? FirstLine => Spans.Count == 0 ? null : Spans.Min(span => span.First);
}

public sealed record LineSpan(int First, int Last);
