using System.Globalization;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Domain.Duels;

public sealed class DuelOpening
{
    private const int CodeCount = 10_000;

    // openCodes are the codes of the open duels that have not expired, so an expired duel's code can be given again (P7).
    public Duel Open(Quiz quiz, Guid creatorId, Location position, IReadOnlyList<Duel> playerDuels,
        IReadOnlyCollection<DuelCode> openCodes, DateTime now)
    {
        quiz.EnsureCanStart(position);
        EnsureHasNoUnfinishedDuel(playerDuels, now);

        return new Duel(quiz.Id, creatorId, FreeCode(openCodes), now);
    }

    // The duel being joined is left out of the player's duels, so its own creator hears that it is
    // their own duel (P4) instead of that they already have an unfinished one.
    public void JoinByCode(Duel duel, Quiz quiz, Guid playerId, Location position, IReadOnlyList<Duel> playerDuels,
        DateTime now)
    {
        if (duel.QuizId != quiz.Id)
        {
            throw new DomainException("Duel nije otvoren na ovom kvizu.");
        }

        quiz.EnsureCanStart(position);
        EnsureHasNoUnfinishedDuel(playerDuels.Where(item => item.Id != duel.Id), now);
        duel.Join(playerId, quiz.Questions, now);
    }

    // An expired open duel is not unfinished: nobody can join it any more (P5, P6). Neither is a duel whose
    // last round has ended or in which a player surrendered (see Duel.IsFinished).
    private static void EnsureHasNoUnfinishedDuel(IEnumerable<Duel> playerDuels, DateTime now)
    {
        if (playerDuels.Any(duel => (duel.Status == DuelStatus.InProgress && !duel.IsFinished(now))
                || (duel.Status == DuelStatus.Open && !duel.IsExpired(now))))
        {
            throw new DomainException("Već imate duel koji nije završen.");
        }
    }

    private static DuelCode FreeCode(IReadOnlyCollection<DuelCode> openCodes)
    {
        var takenCodes = openCodes.Select(code => code.Value).ToHashSet();
        var freeCodes = Enumerable.Range(0, CodeCount)
            .Select(number => number.ToString("D" + DuelCode.Length, CultureInfo.InvariantCulture))
            .Where(code => !takenCodes.Contains(code))
            .ToList();
        if (freeCodes.Count == 0)
        {
            throw new DomainException("Trenutno nema slobodnog koda za duel. Pokušajte ponovo za nekoliko minuta.");
        }

        return new DuelCode(freeCodes[Random.Shared.Next(freeCodes.Count)]);
    }
}
