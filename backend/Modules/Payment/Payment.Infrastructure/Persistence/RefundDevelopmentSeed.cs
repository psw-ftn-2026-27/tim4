using Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.Refunds;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;

namespace Payment.Infrastructure.Persistence;

// Payment-only demo products: they do not create or impersonate Exploration tours.
internal static class RefundDevelopmentSeed
{
    public static async Task SeedAsync(PaymentDbContext dbContext, IIdentityApi identity)
    {
        var buyerId = Guid.Parse("20000000-0000-0000-0000-000000000001");
        var ownerId = Guid.Parse("20000000-0000-0000-0000-000000000002");
        var administratorId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        if (!await identity.ExplorerExistsAsync(buyerId) || !await identity.ExplorerExistsAsync(ownerId)) return;

        var scenarios = new[]
        {
            (EntityId: Guid.Parse("fef00000-0000-0000-0000-000000000001"), Name: "DEMO - Petrovaradin - spreman zahtev", Price: 100L),
            (EntityId: Guid.Parse("fef00000-0000-0000-0000-000000000002"), Name: "DEMO - Centar grada - ceka odgovor", Price: 80L),
            (EntityId: Guid.Parse("fef00000-0000-0000-0000-000000000003"), Name: "DEMO - Dunavska setnja - odbijen zahtev", Price: 60L),
            (EntityId: Guid.Parse("fef00000-0000-0000-0000-000000000004"), Name: "DEMO - Stari grad - odobren povracaj", Price: 120L),
            (EntityId: Guid.Parse("fef00000-0000-0000-0000-000000000005"), Name: "DEMO - Muzeji - podnesi novi zahtev", Price: 90L),
            (EntityId: Guid.Parse("fef00000-0000-0000-0000-000000000006"), Name: "DEMO - Tvrdjava - istekao rok", Price: 70L)
        };
        var existingEntityIds = await dbContext.Purchases.Where(purchase => purchase.UserId == buyerId)
            .SelectMany(purchase => purchase.Items).Select(item => item.EntityId).ToListAsync();
        var missing = scenarios.Where(scenario => !existingEntityIds.Contains(scenario.EntityId)).ToList();
        if (missing.Count == 0) return;

        var wallet = await dbContext.Wallets.Include(value => value.Transactions)
            .SingleOrDefaultAsync(value => value.UserId == buyerId);
        if (wallet is null)
        {
            wallet = new Wallet(buyerId);
            dbContext.Wallets.Add(wallet);
        }
        var now = DateTime.UtcNow;
        wallet.Credit(checked((int)missing.Sum(scenario => scenario.Price) + 500), administratorId, now.AddDays(-10));

        foreach (var scenario in missing)
        {
            var purchasedAt = scenario == scenarios[5] ? now.AddDays(-8) : now.AddDays(-1);
            var product = await dbContext.Products.SingleOrDefaultAsync(value =>
                value.EntityId == scenario.EntityId && value.OwnerId == ownerId);
            if (product is null)
            {
                product = new Product(scenario.EntityId, scenario.Name, ownerId, scenario.Price);
                dbContext.Products.Add(product);
            }
            var cart = new ShoppingCart(buyerId);
            cart.Add(product, [], purchasedAt);
            var checkout = cart.PrepareCheckout([product], [], purchasedAt);
            var purchase = new Purchasing().Complete(cart, wallet, checkout, null, null, cart.TotalToPay, [], purchasedAt);
            dbContext.Purchases.Add(purchase);
            if (scenario == scenarios[4] || scenario == scenarios[5]) continue;

            var request = new RefundRequesting().Request(purchase, purchase.Items[0].Id, buyerId,
                RefundReason.TechnicalProblem, "DEMO: kupljeni sadrzaj se ne otvara. Molim povracaj EC.",
                [], null, now.AddHours(-4));
            if (scenario == scenarios[1])
                request.AskForClarification(administratorId, "Koja greska se prikazuje pri otvaranju sadrzaja?", now.AddHours(-2));
            if (scenario == scenarios[2])
                request.RecordDecision(administratorId, RefundStatus.Rejected,
                    "Pristup je proveren i radi. Dostavite detaljniji opis problema u novom zahtevu.", now.AddHours(-1));
            if (scenario == scenarios[3])
                new RefundApproval().Approve(request, purchase, wallet, administratorId,
                    "Tehnicki problem je potvrdjen. Vracen je ceo placeni iznos.", null, now.AddHours(-1));
            dbContext.RefundRequests.Add(request);
        }
        await dbContext.SaveChangesAsync();
    }
}
