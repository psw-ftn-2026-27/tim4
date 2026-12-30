using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

// The analytics of a tour's challenges need the tour, which knows which key points have a challenge,
// and all sessions of the tour, which know what was reached, unlocked and abandoned. So the rules of
// the analytics live here and not in one of the two aggregates. Only the tour's own author asks for
// it; the application loads the tour by its ID and author, so that rule is not repeated here.
public sealed class ChallengeAnalytics
{
    // executions are all sessions of the tour, in any status.
    public ChallengeFunnel Analyze(Tour tour, IReadOnlyList<TourExecution> executions)
    {
        // P1: only a published tour has analytics.
        if (tour.Status != TourStatus.Published)
        {
            throw new DomainException("Analitika postoji samo za objavljenu turu.");
        }

        // P2: only key points with a bound challenge, in tour order.
        var counted = tour.KeyPoints
            .Where(keyPoint => keyPoint.Challenge is not null)
            .Select(keyPoint => Count(keyPoint, executions))
            .ToList();

        // P7 and P8: the lowest rate is the hardest, every key point that has it; no rate, never hardest.
        var lowestRate = counted.Min(step => step.UnlockRate);
        var steps = counted
            .Select(step => step with { IsHardest = step.UnlockRate is not null && step.UnlockRate == lowestRate })
            .ToList();

        return new ChallengeFunnel(steps);
    }

    private static ChallengeFunnelStep Count(KeyPoint keyPoint, IReadOnlyList<TourExecution> executions)
    {
        // A session whose plan does not ask for the challenge says nothing about how hard it is, unless the
        // tourist unlocked the story before the plan changed.
        var reached = executions
            .Where(execution => execution.HasReached(keyPoint.Id)
                && (execution.AsksForChallengeAt(keyPoint.Id) || execution.HasUnlocked(keyPoint.Id)))
            .ToList();

        // P4: a session unlocked without solving is left out of the rate and the average. Sessions still in
        // progress count as well, so a session standing at a locked key point lowers the rate until it unlocks;
        // the analytics covers sessions in every status by design.
        var rated = reached
            .Where(execution => UnlockOf(execution, keyPoint.Id)?.UnlockedBy != StoryUnlockMethod.ChallengeInactive)
            .ToList();
        // P5: a session whose challenge was solved before reaching the key point counts in the rate.
        var solved = rated
            .Where(execution => UnlockOf(execution, keyPoint.Id)?.UnlockedBy == StoryUnlockMethod.Solving)
            .ToList();

        // P6: abandoned while the story of the reached key point was still locked.
        var abandonedWhileLocked = reached.Count(execution =>
            execution.Status == TourExecutionStatus.Abandoned && !execution.HasUnlocked(keyPoint.Id));

        return new ChallengeFunnelStep(
            keyPoint.Id,
            keyPoint.Name,
            reached.Count,
            solved.Count,
            // P8: with no counted session at the key point there is no rate.
            rated.Count == 0 ? null : (double)solved.Count / rated.Count,
            AverageMinutesToUnlock(keyPoint.Id, solved),
            abandonedWhileLocked,
            false);
    }

    // P3 and P5: from reaching the key point to unlocking its story, only for sessions whose challenge
    // was not already solved when the key point was reached.
    private static int? AverageMinutesToUnlock(Guid keyPointId, List<TourExecution> solved)
    {
        var minutes = solved
            .Select(execution => (Reached: ReachedOf(execution, keyPointId), Unlocked: UnlockOf(execution, keyPointId)!))
            .Where(pair => pair.Reached.WasChallengeSolvedWhenReached != true)
            .Select(pair => (pair.Unlocked.UnlockedAt - pair.Reached.ReachedAt).TotalMinutes)
            .ToList();

        return minutes.Count == 0 ? null : (int)Math.Round(minutes.Average(), MidpointRounding.AwayFromZero);
    }

    private static ReachedKeyPoint ReachedOf(TourExecution execution, Guid keyPointId) =>
        execution.ReachedKeyPoints.Single(reached => reached.KeyPointId == keyPointId);

    private static UnlockedKeyPoint? UnlockOf(TourExecution execution, Guid keyPointId) =>
        execution.UnlockedKeyPoints.SingleOrDefault(unlocked => unlocked.KeyPointId == keyPointId);
}
