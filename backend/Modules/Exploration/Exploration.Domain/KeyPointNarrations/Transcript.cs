using Shared.Domain.Exceptions;

namespace Exploration.Domain.KeyPointNarrations;

// The text of a take. The tourist reads it when listening is not possible, and a generated take
// is spoken from it.
public sealed record Transcript
{
    public const int MaximumLength = 2000;

    public string Text { get; private init; }

    private Transcript()
    {
        Text = null!;
    }

    public Transcript(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("Priča mora imati tekst.");
        }
        if (text.Length > MaximumLength)
        {
            throw new DomainException($"Tekst priče može imati najviše {MaximumLength} znakova.");
        }

        Text = text.Trim();
    }
}
