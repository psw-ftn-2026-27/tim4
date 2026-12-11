using Games.Domain.Badges;

namespace Games.Tests.Integration.Seeds;

// A badge is awarded only by archiving its hunt, so the badges are built in TreasureHuntSeed and listed here.
internal static class BadgeSeed
{
    public static readonly Badge ExplorerVineyardGoldBadge = TreasureHuntSeed.ExplorerVineyardGoldBadge;
    public static readonly Badge SecondExplorerVineyardSilverBadge = TreasureHuntSeed.SecondExplorerVineyardSilverBadge;

    public static Badge[] All => [ExplorerVineyardGoldBadge, SecondExplorerVineyardSilverBadge];
}
