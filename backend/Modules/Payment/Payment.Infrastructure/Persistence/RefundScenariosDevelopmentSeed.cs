using Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Refunds;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;

namespace Payment.Infrastructure.Persistence;

// Synthetic Payment-only content. PersonalCircumstances uses a known fixture fact (not started),
// never a simulated response from the Exploration contract for real tours.
internal static class RefundScenariosDevelopmentSeed
{
    private static readonly Guid Administrator = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid SharedMuseum = Guid.Parse("fef20000-0000-0000-0000-000000000001");
    private static readonly Guid SharedRoute = Guid.Parse("fef20000-0000-0000-0000-000000000002");

    public static async Task SeedAsync(PaymentDbContext context, IIdentityApi identity)
    {
        var now = DateTime.UtcNow;
        var users = await identity.GetExplorersByIdsAsync([User(1), User(2), User(3)]);
        // This optional fourth demo account is created through the normal registration endpoint.
        // Payment never writes Identity tables or creates users through its read-only contract.
        var fourth = await identity.FindExplorerByEmailAsync("explorer4@explorer.dev");
        if (fourth is not null) users.Add(fourth);
        for (var buyer = 1; buyer <= 4; buyer++)
        {
            if (buyer == 4 && fourth is null) continue;
            var buyerId = buyer == 4 ? fourth!.Id : User(buyer);
            var ownerId = User(buyer == 2 ? 1 : 2);
            if (!users.Any(user => user.Id == buyerId) || !users.Any(user => user.Id == ownerId)) continue;
            var existing = await context.Purchases.Where(purchase => purchase.UserId == buyerId)
                .SelectMany(purchase => purchase.Items).Select(item => item.EntityId).ToListAsync();
            var missing = Scenarios(buyer).Where(scenario => !existing.Contains(scenario.EntityId))
                .OrderByDescending(scenario => scenario.DaysAgo).ToList();
            if (missing.Count == 0) continue;

            var wallet = await context.Wallets.Include(value => value.Transactions)
                .SingleOrDefaultAsync(value => value.UserId == buyerId);
            if (wallet is null)
            {
                wallet = new Wallet(buyerId);
                context.Wallets.Add(wallet);
            }
            wallet.Credit(checked((int)missing.Sum(scenario => scenario.Price) + 1000), Administrator, now.AddDays(-170));
            foreach (var scenario in missing)
            {
                var product = await context.Products.SingleOrDefaultAsync(value =>
                    value.EntityId == scenario.EntityId && value.OwnerId == ownerId);
                if (product is null)
                {
                    product = new Product(scenario.EntityId, scenario.Name, ownerId, scenario.Price);
                    context.Products.Add(product);
                }
                var cart = new ShoppingCart(buyerId);
                var purchasedAt = now.AddDays(-scenario.DaysAgo);
                cart.Add(product, [], purchasedAt);
                var checkout = cart.PrepareCheckout([product], [], purchasedAt);
                var purchase = new Purchasing().Complete(cart, wallet, checkout, null, null, cart.TotalToPay, [], purchasedAt);
                context.Purchases.Add(purchase);
                if (scenario.Reason is null) continue;
                AddRequests(context, scenario, purchase, wallet, purchasedAt.AddHours(12));
            }
            await context.SaveChangesAsync();
        }
    }

    private static void AddRequests(PaymentDbContext context, Scenario scenario, Purchase purchase, Wallet wallet, DateTime at)
    {
        List<RefundRequest> previous = [];
        for (var attempt = 0; attempt <= scenario.RepeatedRequests; attempt++)
        {
            var submittedAt = at.AddHours(attempt * 2);
            var description = scenario.Reason switch
            {
                RefundReason.PersonalCircumstances => "DEMO: putovanje je otkazano zbog ličnih okolnosti. Tura nije započeta.",
                RefundReason.ContentMismatch => "DEMO: opis najavljuje pristup tvrđavi, ali kupljeni sadržaj ne obuhvata taj deo.",
                RefundReason.TourCannotBeCompleted => "DEMO: prolaz na označenoj ruti je zatvoren i ne postoji navedena alternativna putanja.",
                _ => "DEMO: stranica kupljenog sadržaja prijavljuje grešku i ključne tačke se ne učitavaju."
            };
            var request = new RefundRequesting().Request(purchase, purchase.Items[0].Id, purchase.UserId,
                scenario.Reason!.Value, description, previous, false, submittedAt);
            context.RefundRequests.Add(request);
            previous.Add(request);
            if (attempt < scenario.RepeatedRequests)
            {
                request.RecordDecision(Administrator, RefundStatus.Rejected,
                    "Navedite konkretno mesto i korake koji dovode do problema; opis nije dovoljan za odluku.", submittedAt.AddMinutes(30));
                continue;
            }
            if (scenario.Outcome is Outcome.Waiting or Outcome.Answered)
            {
                request.AskForClarification(Administrator, "Navedite datum pokušaja, konkretnu lokaciju i poruku greške.", submittedAt.AddMinutes(30));
                if (scenario.Outcome == Outcome.Answered)
                    request.AddMessage(purchase.UserId, "Problem se javlja na drugoj tački. Pri otvaranju se prikazuje greška 500.", submittedAt.AddHours(1));
            }
            if (scenario.Outcome == Outcome.Rejected)
                request.RecordDecision(Administrator, RefundStatus.Rejected,
                    "Pristup je proveren. Dostavljeni podaci ne potvrđuju opisani problem; možete dopuniti podatke u novom zahtevu dok rok važi.", submittedAt.AddHours(2));
            if (scenario.Outcome == Outcome.Approved)
                new RefundApproval().Approve(request, purchase, wallet, Administrator,
                    "Problem sa sadržajem je potvrđen. Vraćen je stvarno plaćeni iznos EC.", false, submittedAt.AddHours(3));
        }
    }

    private static List<Scenario> Scenarios(int buyer)
    {
        List<Scenario> result = [];
        if (buyer == 1)
        {
            for (var index = 0; index < 6; index++)
                result.Add(Item(buyer, index, $"DEMO - Novosadske priče {index + 1}", 50 + index * 10, 45 + index));
            result.Add(Item(buyer, 6, "DEMO - Muzej bez dostupnog sadržaja", 100, 2, RefundReason.TechnicalProblem) with { EntityId = SharedMuseum });
            result.Add(Item(buyer, 7, "DEMO - Zatvorena dunavska ruta", 100, 3, RefundReason.TourCannotBeCompleted, Outcome.Waiting) with { EntityId = SharedRoute });
            result.Add(Item(buyer, 8, "DEMO - Skriveni prolazi tvrđave", 90, 4, RefundReason.ContentMismatch, Outcome.Answered, 1));
            result.Add(Item(buyer, 9, "DEMO - Stare gradske kapije", 80, 5, RefundReason.TechnicalProblem, Outcome.Pending, 1));
            result.Add(Item(buyer, 10, "DEMO - Pogled sa bedema", 70, 6, RefundReason.ContentMismatch, Outcome.Rejected));
            result.Add(Item(buyer, 11, "DEMO - Priče sa obale", 60, 1, RefundReason.TechnicalProblem, Outcome.Answered));
        }
        else if (buyer == 2)
        {
            for (var index = 0; index < 9; index++)
            {
                var outcome = index == 1 ? Outcome.Rejected : index == 2 ? Outcome.Waiting : Outcome.Pending;
                var repeats = index == 0 ? 2 : index == 3 ? 1 : 0;
                result.Add(Item(buyer, index, $"DEMO - Otkazano putovanje {index + 1}", 60 + index * 10,
                    2 + index % 4, RefundReason.PersonalCircumstances, outcome, repeats));
            }
            result.Add(Item(buyer, 10, "DEMO - Nova šetnja za podnošenje zahteva", 75, 1));
        }
        else if (buyer == 3)
        {
            result.Add(Item(buyer, 0, "DEMO - Muzej bez dostupnog sadržaja", 100, 4, RefundReason.TechnicalProblem, Outcome.Approved) with { EntityId = SharedMuseum });
            result.Add(Item(buyer, 1, "DEMO - Zatvorena dunavska ruta", 100, 3, RefundReason.TourCannotBeCompleted, Outcome.Approved) with { EntityId = SharedRoute });
            result.Add(Item(buyer, 2, "DEMO - Nedostupna izložba", 85, 15, RefundReason.ContentMismatch, Outcome.Approved));
            result.Add(Item(buyer, 3, "DEMO - Stara ruta kroz podgrađe", 65, 40, RefundReason.TourCannotBeCompleted, Outcome.Approved));
            result.Add(Item(buyer, 4, "DEMO - Digitalni vodič sa greškom", 55, 70, RefundReason.TechnicalProblem, Outcome.Approved));
            result.Add(Item(buyer, 5, "DEMO - Nedostupan vidikovac", 95, 100, RefundReason.ContentMismatch, Outcome.Approved));
            result.Add(Item(buyer, 6, "DEMO - Razjašnjen problem sa mapom", 45, 2, RefundReason.TechnicalProblem, Outcome.Rejected));
            result.Add(Item(buyer, 7, "DEMO - Uspešna šetnja centrom", 40, 20));
            result.Add(Item(buyer, 8, "DEMO - Uspešna šetnja obalom", 50, 60));
            result.Add(Item(buyer, 9, "DEMO - Uspešan obilazak tvrđave", 60, 120));
            result.Add(Item(buyer, 10, "DEMO - Nova kupovina za povraćaj", 80, 1));
            result.Add(Item(buyer, 11, "DEMO - Besplatna gradska šetnja", 0, 1));
        }
        else
        {
            result.Add(Item(buyer, 0, "DEMO - Muzej bez dostupnog sadržaja", 100, 3, RefundReason.TechnicalProblem, Outcome.Approved) with { EntityId = SharedMuseum });
            result.Add(Item(buyer, 1, "DEMO - Zatvorena dunavska ruta", 100, 4, RefundReason.TourCannotBeCompleted, Outcome.Approved) with { EntityId = SharedRoute });
            result.Add(Item(buyer, 2, "DEMO - Potvrđena greška audio-vodiča", 60, 10, RefundReason.TechnicalProblem, Outcome.Approved));
            result.Add(Item(buyer, 3, "DEMO - Uspešna poseta galeriji", 40, 35));
            result.Add(Item(buyer, 4, "DEMO - Uspešna šetnja parkom", 50, 65));
            result.Add(Item(buyer, 5, "DEMO - Nova kupovina četvrtog kupca", 70, 1));
        }
        return result;
    }

    private static Guid User(int number) => Guid.Parse($"20000000-0000-0000-0000-{number:D12}");

    private static Scenario Item(int buyer, int number, string name, long price, int daysAgo,
        RefundReason? reason = null, Outcome outcome = Outcome.Pending, int repeats = 0) =>
        new(Guid.Parse($"fef10000-0000-0000-0000-{buyer * 100 + number:D12}"), name, price, daysAgo, reason, outcome, repeats);

    private enum Outcome { Pending, Waiting, Answered, Rejected, Approved }
    private sealed record Scenario(Guid EntityId, string Name, long Price, int DaysAgo, RefundReason? Reason,
        Outcome Outcome, int RepeatedRequests);
}
