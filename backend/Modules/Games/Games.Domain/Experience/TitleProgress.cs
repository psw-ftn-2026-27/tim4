namespace Games.Domain.Experience;

public sealed class TitleProgress
{
    public static IReadOnlyList<(PlayerTitle Title, int RequiredXp)> Thresholds { get; } =
        Array.AsReadOnly<(PlayerTitle Title, int RequiredXp)>(
        [
            (PlayerTitle.Beginner, 0),
            (PlayerTitle.Explorer, 250),
            (PlayerTitle.Adventurer, 750),
            (PlayerTitle.Champion, 1500)
        ]);

    public int TotalXp { get; }
    public PlayerTitle CurrentTitle { get; }
    public int CurrentTitleXp { get; }
    public PlayerTitle? NextTitle { get; }
    public int? NextTitleXp { get; }
    public IReadOnlyList<(PlayerTitle Title, DateTime ReachedAt)> History { get; }

    private TitleProgress(int totalXp, int currentIndex, IReadOnlyList<(PlayerTitle Title, DateTime ReachedAt)> history)
    {
        TotalXp = totalXp;
        (CurrentTitle, CurrentTitleXp) = Thresholds[currentIndex];
        if (currentIndex + 1 < Thresholds.Count)
        {
            (NextTitle, NextTitleXp) = Thresholds[currentIndex + 1];
        }
        History = history;
    }

    public static TitleProgress FromAwards(IEnumerable<(int Xp, DateTime EarnedAt)> chronologicalAwards)
    {
        var xp = 0;
        var currentIndex = 0;
        var history = new List<(PlayerTitle Title, DateTime ReachedAt)>();
        foreach (var (amount, earnedAt) in chronologicalAwards)
        {
            xp = checked(xp + amount);
            while (currentIndex + 1 < Thresholds.Count && Thresholds[currentIndex + 1].RequiredXp <= xp)
            {
                currentIndex++;
                history.Add((Thresholds[currentIndex].Title, earnedAt));
            }
        }

        return new TitleProgress(xp, currentIndex, history);
    }
}
