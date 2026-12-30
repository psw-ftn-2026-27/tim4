using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

// The code a friend enters to join a duel.
public sealed record DuelCode
{
    public const int Length = 4;

    public string Value { get; private init; }

    public DuelCode(string value)
    {
        if (value is null || value.Length != Length || !value.All(char.IsAsciiDigit))
        {
            throw new DomainException($"Kod duela ima tačno {Length} cifre.");
        }

        Value = value;
    }
}
