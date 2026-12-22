namespace Exploration.Domain.KeyPointNarrations;

// How tourists listened to the stories of one tour: per key point with a story, in tour order, and
// the author's own voice compared with generated audio.
public sealed record TourListeningStats(
    IReadOnlyList<KeyPointListeningStats> KeyPoints,
    // Recorded and uploaded takes; null while none of them was played.
    double? AuthorVoiceCompletionRate,
    // Null while no generated take was played.
    double? GeneratedCompletionRate,
    // The key point with the lowest completion rate; null while no story was played.
    Guid? WeakestKeyPointId);
