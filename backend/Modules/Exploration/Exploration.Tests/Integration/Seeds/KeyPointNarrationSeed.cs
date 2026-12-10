using Exploration.Domain.KeyPointNarrations;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class KeyPointNarrationSeed
{
    private static readonly DateTime Recorded = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public static readonly KeyPointNarration StationStoryWithTwoTakes;
    public static readonly KeyPointNarration LimanCampusStoryWithoutChosenTake;
    public static readonly KeyPointNarration VineyardsStartStoryWithActiveTake;
    public static readonly KeyPointNarration VineyardsCellarStoryWithActiveGeneratedTake;

    static KeyPointNarrationSeed()
    {
        var editing = new NarrationEditing();

        var station = TourSeed.DraftWithKeyPoints;
        StationStoryWithTwoTakes = editing.AddTake(station, station.KeyPoints[0].Id, WellKnownUsers.Explorer, null,
            NarrationSource.Recorded, new AudioClip("seed-stanica-1.webm", 75), new Transcript("Stanica je otvorena 1964. godine."), null, Recorded);
        editing.AddTake(station, station.KeyPoints[0].Id, WellKnownUsers.Explorer, StationStoryWithTwoTakes,
            NarrationSource.Uploaded, new AudioClip("seed-stanica-2.mp3", 90), new Transcript("Stanica je otvorena 1964. godine, na mestu starog polja."), null, Recorded);

        var liman = TourSeed.PublishableLimanWithUnchosenStory;
        LimanCampusStoryWithoutChosenTake = editing.AddTake(liman, liman.KeyPoints[0].Id, WellKnownUsers.Explorer, null,
            NarrationSource.Recorded, new AudioClip("seed-liman-1.webm", 60), new Transcript("Kampus je izgrađen sedamdesetih godina."), null, Recorded);

        // The tour is already published, which NarrationEditing refuses, so these stories are built
        // through the narration itself. The last key point of the tour has no story.
        var vineyards = TourSeed.PublishedVineyardsByBicycleEasy;
        VineyardsStartStoryWithActiveTake = new KeyPointNarration(vineyards.Id, vineyards.KeyPoints[0].Id);
        var startTake = VineyardsStartStoryWithActiveTake.AddTake(NarrationSource.Recorded, new AudioClip("seed-vinogradi-1.webm", 80), new Transcript("Prvu lozu ovde je zasadio deda današnjeg vlasnika."), null, Recorded);
        VineyardsStartStoryWithActiveTake.ChooseActiveTake(startTake.Id);

        VineyardsCellarStoryWithActiveGeneratedTake = new KeyPointNarration(vineyards.Id, vineyards.KeyPoints[1].Id);
        var cellarTake = VineyardsCellarStoryWithActiveGeneratedTake.AddTake(NarrationSource.Generated, new AudioClip("seed-vinogradi-2.mp3", 45), new Transcript("Podrum je iskopan u lesu i leti i zimi ima istu temperaturu."), new VoiceSettings("sr-RS-zenski", 1), Recorded);
        VineyardsCellarStoryWithActiveGeneratedTake.ChooseActiveTake(cellarTake.Id);
    }

    public static KeyPointNarration[] All => [StationStoryWithTwoTakes, LimanCampusStoryWithoutChosenTake, VineyardsStartStoryWithActiveTake, VineyardsCellarStoryWithActiveGeneratedTake];
}
