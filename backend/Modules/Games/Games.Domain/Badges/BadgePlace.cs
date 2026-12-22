using Shared.Domain.Exceptions;

namespace Games.Domain.Badges;

// The place on a hunt's leaderboard that a badge rewards. The title and the image follow from it, so only the place is stored.
public sealed record BadgePlace
{
    public const int First = 1;
    public const int Last = 3;

    public int Value { get; private init; }

    public BadgePlace(int value)
    {
        if (value is < First or > Last)
        {
            throw new DomainException($"Bedž se dodeljuje samo za mesta od {First} do {Last}.");
        }

        Value = value;
    }

    public string Title()
    {
        return Value switch
        {
            1 => "Zlatni tragač",
            2 => "Srebrni tragač",
            _ => "Bronzani tragač"
        };
    }

    public string ImageUrl()
    {
        return Value switch
        {
            1 => "/images/bedzevi/zlatni-tragac.svg",
            2 => "/images/bedzevi/srebrni-tragac.svg",
            _ => "/images/bedzevi/bronzani-tragac.svg"
        };
    }
}
