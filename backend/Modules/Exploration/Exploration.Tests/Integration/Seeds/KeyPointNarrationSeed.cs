using Exploration.Domain.KeyPointNarrations;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class KeyPointNarrationSeed
{
    private static readonly DateTime Recorded = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public static readonly KeyPointNarration StationStoryWithTwoTakesSecondTrimmed;
    public static readonly KeyPointNarration LimanCampusStoryWithoutChosenTake;

    static KeyPointNarrationSeed()
    {
        var editing = new NarrationEditing();

        var station = TourSeed.DraftWithKeyPoints;
        StationStoryWithTwoTakesSecondTrimmed = editing.AddTake(station, station.KeyPoints[0].Id, WellKnownUsers.Explorer, null,
            new NarrationTakeContent(NarrationSource.Recorded, new AudioClip("seed-stanica-1.webm", 75), new Transcript("Stanica je otvorena 1964. godine."), null), Recorded);
        editing.AddTake(station, station.KeyPoints[0].Id, WellKnownUsers.Explorer, StationStoryWithTwoTakesSecondTrimmed,
            new NarrationTakeContent(NarrationSource.Uploaded, new AudioClip("seed-stanica-2.mp3", 90), new Transcript("Stanica je otvorena 1964. godine, na mestu starog polja."), null), Recorded);
        editing.TrimTake(station, WellKnownUsers.Explorer, StationStoryWithTwoTakesSecondTrimmed, StationStoryWithTwoTakesSecondTrimmed.Takes[1].Id, new AudioTrim(10, 80));

        var liman = TourSeed.PublishableLimanWithUnchosenStory;
        LimanCampusStoryWithoutChosenTake = editing.AddTake(liman, liman.KeyPoints[0].Id, WellKnownUsers.Explorer, null,
            new NarrationTakeContent(NarrationSource.Recorded, new AudioClip("seed-liman-1.webm", 60), new Transcript("Kampus je izgrađen sedamdesetih godina."), null), Recorded);
    }

    public static KeyPointNarration[] All => [StationStoryWithTwoTakesSecondTrimmed, LimanCampusStoryWithoutChosenTake, TourSeed.VineyardsStartStoryWithActiveTrimmedTake, TourSeed.VineyardsCellarStoryWithActiveGeneratedTake];
}
