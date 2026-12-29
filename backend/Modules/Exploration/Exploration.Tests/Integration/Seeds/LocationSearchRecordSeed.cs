using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class LocationSearchRecordSeed
{
    // Ten searches in one zone of Klisa that found fewer than three tours on average, within the
    // last three weeks: the zone is underserved.
    public static readonly LocationSearchRecord UnderservedKlisaSearch1;
    public static readonly LocationSearchRecord UnderservedKlisaSearch2;
    public static readonly LocationSearchRecord UnderservedKlisaSearch3;
    public static readonly LocationSearchRecord UnderservedKlisaSearch4;
    public static readonly LocationSearchRecord UnderservedKlisaSearch5;
    public static readonly LocationSearchRecord UnderservedKlisaSearch6;
    public static readonly LocationSearchRecord UnderservedKlisaSearch7;
    public static readonly LocationSearchRecord UnderservedKlisaSearch8;
    public static readonly LocationSearchRecord UnderservedKlisaSearch9;
    public static readonly LocationSearchRecord UnderservedKlisaSearch10;
    // The same zone, long before any period the tests choose.
    public static readonly LocationSearchRecord KlisaSearchBeforeThePeriod;
    // Searches at the first key point of TourSeed.PublishedVineyards, before it was published.
    public static readonly LocationSearchRecord VineyardsSearchBeforeTheTourWasPublished1;
    public static readonly LocationSearchRecord VineyardsSearchBeforeTheTourWasPublished2;
    // One search that found many tours, in a zone with no published tour.
    public static readonly LocationSearchRecord TelepSearchWithManyResults;

    static LocationSearchRecordSeed()
    {
        UnderservedKlisaSearch1 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["istorija"], null, null, null, null, null), 0, DateTime.UtcNow.AddDays(-1));
        UnderservedKlisaSearch2 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["istorija"], null, null, 500, null, null), 1, DateTime.UtcNow.AddDays(-2));
        UnderservedKlisaSearch3 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Moderate], ["istorija", "priroda"], null, null, null, null, null), 0, DateTime.UtcNow.AddDays(-3));
        UnderservedKlisaSearch4 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["Istorija"], null, null, null, null, null), 2, DateTime.UtcNow.AddDays(-5));
        UnderservedKlisaSearch5 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy, TourDifficulty.Moderate], ["priroda"], null, 100, 500, null, null), 1, DateTime.UtcNow.AddDays(-8));
        UnderservedKlisaSearch6 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["istorija"], null, null, 500, null, null), 0, DateTime.UtcNow.AddDays(-9));
        UnderservedKlisaSearch7 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Hard], ["grad"], null, null, null, null, null), 3, DateTime.UtcNow.AddDays(-12));
        UnderservedKlisaSearch8 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["istorija"], null, null, null, null, null), 0, DateTime.UtcNow.AddDays(-15));
        UnderservedKlisaSearch9 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Moderate], ["priroda"], null, null, null, null, null), 1, DateTime.UtcNow.AddDays(-18));
        UnderservedKlisaSearch10 = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["istorija"], null, null, 500, null, null), 2, DateTime.UtcNow.AddDays(-20));
        KlisaSearchBeforeThePeriod = new(WellKnownUsers.SecondExplorer, new Location(45.2950, 19.8150), 2, new LocationSearchCriteria(null, [TourDifficulty.Easy], ["istorija"], null, null, null, null, null), 0, DateTime.UtcNow.AddDays(-100));
        VineyardsSearchBeforeTheTourWasPublished1 = new(WellKnownUsers.SecondExplorer, new Location(45.2010, 19.9350), 3, new LocationSearchCriteria(null, [TourDifficulty.Moderate], ["vino"], null, null, null, null, null), 0, DateTime.UtcNow.AddDays(-6));
        VineyardsSearchBeforeTheTourWasPublished2 = new(WellKnownUsers.SecondExplorer, new Location(45.2010, 19.9350), 3, new LocationSearchCriteria(null, [], ["vino"], null, null, null, null, null), 1, DateTime.UtcNow.AddDays(-4));
        TelepSearchWithManyResults = new(WellKnownUsers.SecondExplorer, new Location(45.2400, 19.8000), 5, new LocationSearchCriteria("šetnja", [], [], null, null, null, null, null), 6, DateTime.UtcNow.AddDays(-3));
    }

    public static object[] All =>
    [
        UnderservedKlisaSearch1,
        UnderservedKlisaSearch2,
        UnderservedKlisaSearch3,
        UnderservedKlisaSearch4,
        UnderservedKlisaSearch5,
        UnderservedKlisaSearch6,
        UnderservedKlisaSearch7,
        UnderservedKlisaSearch8,
        UnderservedKlisaSearch9,
        UnderservedKlisaSearch10,
        KlisaSearchBeforeThePeriod,
        VineyardsSearchBeforeTheTourWasPublished1,
        VineyardsSearchBeforeTheTourWasPublished2,
        TelepSearchWithManyResults,
    ];
}
