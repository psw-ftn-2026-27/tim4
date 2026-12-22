namespace Payment.Domain.Refunds;

public sealed record RefundRiskSignal(string Name, string Explanation, double Points);
public sealed record RefundRiskMonth(DateTime Month, int PaidItems, int Requests, int Approved, int Rejected);
public sealed record RefundRiskResult(int? Score, string Reliability, int PaidItems, int RequestedItems,
    IReadOnlyList<RefundRiskSignal> Signals, IReadOnlyList<RefundRiskMonth> Timeline, string Description);

public sealed class RefundRiskAssessment
{
    // Provisional advisory weights. No decision or access rule uses this result.
    // Without confirmed abuse and usage evidence we never assign a high-risk score.
    public RefundRiskResult Assess(Guid buyerId, IReadOnlyCollection<RefundPurchaseObservation> purchases,
        IReadOnlyCollection<RefundObservation> observations, DateTime now)
    {
        var since = now.AddDays(-180);
        var paid = purchases.Where(item => item.PurchasedAt >= since && item.PurchasedAt <= now).ToList();
        var requests = observations.Where(request => request.SubmittedAt >= since && request.SubmittedAt <= now).ToList();
        var own = requests.Where(request => request.BuyerId == buyerId).ToList();
        var requestedItems = own.Select(request => request.PurchaseItemId).Distinct().Count();
        var weightedPurchases = paid.Sum(item => Weight(item.PurchasedAt, now));
        var unapproved = own.GroupBy(request => request.PurchaseItemId)
            .Where(group => group.All(request => request.Status != RefundStatus.Approved))
            .Select(group => group.OrderByDescending(request => request.SubmittedAt).First()).ToList();
        var peerEntities = requests.Where(request => request.BuyerId != buyerId)
            .GroupBy(request => request.EntityId)
            .Where(group => group.Select(request => request.BuyerId).Distinct().Count() >= 2)
            .Select(group => group.Key).ToHashSet();
        var weightedRequests = unapproved.Sum(request => Weight(request.SubmittedAt, now));
        var contextualRequests = unapproved.Sum(request => Weight(request.SubmittedAt, now)
            * (peerEntities.Contains(request.EntityId) ? 0.5 : 1));
        var ratioPoints = weightedPurchases == 0 ? 0 : Math.Min(35, 35 * contextualRequests / weightedPurchases);
        var personalPoints = weightedRequests == 0 ? 0 : 20 * unapproved
            .Where(request => request.Reason == RefundReason.PersonalCircumstances)
            .Sum(request => Weight(request.SubmittedAt, now) * (peerEntities.Contains(request.EntityId) ? 0.5 : 1)) / weightedRequests;
        var repeatPoints = Math.Min(10, own.GroupBy(request => request.PurchaseItemId)
            .Where(group => group.All(request => request.Status != RefundStatus.Approved))
            .Sum(group => Math.Max(0, group.Count() - 1) * Weight(group.Max(request => request.SubmittedAt), now) * 2));
        var recentRate = Rate(paid, unapproved, now.AddDays(-30), now);
        var previousRate = Rate(paid, unapproved, now.AddDays(-60), now.AddDays(-30));
        var comparable = paid.Count(item => item.PurchasedAt >= now.AddDays(-60) && item.PurchasedAt < now.AddDays(-30)) >= 3
            && paid.Count(item => item.PurchasedAt >= now.AddDays(-30)) >= 3;
        var trendPoints = comparable ? Math.Min(15, Math.Max(0, recentRate - previousRate) * 15) : 0;
        var enough = paid.Count >= 5 && requestedItems >= 3;
        var pattern = new RefundRiskPattern(paid.Count, requestedItems, unapproved.Count,
            unapproved.Count(request => request.Reason == RefundReason.PersonalCircumstances),
            own.GroupBy(request => request.PurchaseItemId)
                .Where(group => group.All(request => request.Status != RefundStatus.Approved))
                .Sum(group => Math.Max(0, group.Count() - 1)),
            own.Where(request => request.Status == RefundStatus.Approved)
                .Select(request => request.PurchaseItemId).Distinct().Count(),
            unapproved.Count(request => peerEntities.Contains(request.EntityId)), comparable, recentRate, previousRate,
            unapproved.All(request => request.SubmittedAt < now.AddDays(-30)));
        List<RefundRiskSignal> signals =
        [
            new("Učestalost zahteva", $"{requestedItems} različitih stavki sa zahtevom od {paid.Count} plaćenih stavki u poslednjih 180 dana. Do 35 poena za ponderisani odnos. Težina kupovina i zahteva prepolovljava se na svakih 90 dana starosti.", Math.Round(ratioPoints, 1)),
            new("Lične okolnosti", "Do 20 poena za ponderisani udeo ličnih razloga među neodobrenim reklamacijama, bez zaključka da je razlog neistinit.", Math.Round(personalPoints, 1)),
            new("Ponovljeni zahtevi", "Do dva poena po ponovljenom podnošenju za istu stavku, ukupno najviše 10, uz umanjenje prema starosti. Samo odbijanje nije dokaz zloupotrebe.", Math.Round(repeatPoints, 1)),
            new("Promena ponašanja", comparable ? "Do 15 poena za porast stope zahteva za stavke kupljene u poslednjih 30 u odnosu na prethodnih 30 dana." : "Nema najmanje tri plaćene stavke u oba perioda za poređenje.", Math.Round(trendPoints, 1)),
            new("Kontekst reklamacija", $"{unapproved.Count(request => peerEntities.Contains(request.EntityId))} stavki ima žalbe još najmanje dva kupca na isti sadržaj; njihov doprinos je prepolovljen. Odobrene reklamacije ne povećavaju skor.", 0),
            new("Nedostajući dokazi", "Nema strukturirane oznake potvrđene neosnovane žalbe ni dostupne evidencije korišćenja ture. Odbijanje i izostanak odgovora nisu dokaz zloupotrebe. Skor je ograničen na 59/100.", 0)
        ];
        var firstMonth = new DateTime(since.Year, since.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthCount = (now.Year - since.Year) * 12 + now.Month - since.Month + 1;
        var months = Enumerable.Range(0, monthCount).Select(index =>
        {
            var month = firstMonth.AddMonths(index);
            var next = month.AddMonths(1);
            var monthly = own.Where(request => request.SubmittedAt >= month && request.SubmittedAt < next).ToList();
            return new RefundRiskMonth(month, paid.Count(item => item.PurchasedAt >= month && item.PurchasedAt < next),
                monthly.Count, monthly.Count(request => request.Status == RefundStatus.Approved),
                monthly.Count(request => request.Status == RefundStatus.Rejected));
        }).ToList();
        return new RefundRiskResult(enough ? Math.Min(59, (int)Math.Round(ratioPoints + personalPoints + repeatPoints + trendPoints)) : null,
            enough ? "Ograničena — nedostaju dokazi o korišćenju i neosnovanosti žalbi." : "Nedovoljno podataka — potrebno je najmanje pet plaćenih stavki i zahtevi za tri različite stavke.",
            paid.Count, requestedItems, signals, months, new RefundRiskNarrative().Describe(pattern));
    }

    private static double Weight(DateTime at, DateTime now) => Math.Pow(0.5, (now - at).TotalDays / 90);

    private static double Rate(List<RefundPurchaseObservation> paid, List<RefundObservation> requests, DateTime from, DateTime to)
    {
        var items = paid.Where(item => item.PurchasedAt >= from && item.PurchasedAt < to).Select(item => item.ItemId).ToHashSet();
        return items.Count == 0 ? 0 : (double)requests.Count(request => items.Contains(request.PurchaseItemId)) / items.Count;
    }
}
