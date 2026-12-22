using Microsoft.EntityFrameworkCore;
using Payment.Application.PersonalWallet;
using Payment.Application.Wallets;
using Payment.Domain.Wallets;
using Payment.Domain.Refunds;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Wallets;

internal sealed class WalletReadRepository : IWalletReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public WalletReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Dictionary<Guid, long>> GetBalancesAsync(IReadOnlyCollection<Guid> userIds) => _dbContext.Wallets
        .Where(wallet => userIds.Contains(wallet.UserId))
        .Select(wallet => new { wallet.UserId, wallet.Balance })
        .ToDictionaryAsync(wallet => wallet.UserId, wallet => wallet.Balance);

    public Task<WalletBalanceDto?> GetBalanceAsync(Guid userId) => _dbContext.Wallets
        .Where(wallet => wallet.UserId == userId)
        .Select(wallet => new WalletBalanceDto(wallet.Balance))
        .SingleOrDefaultAsync();

    public async Task<PageResult<WalletTransactionDto>> GetTransactionsAsync(
        Guid userId, int page, int pageSize, TransactionStatus? status)
    {
        var transactions = _dbContext.Wallets.Where(wallet => wallet.UserId == userId)
            .SelectMany(wallet => wallet.Transactions);
        transactions = status switch
        {
            TransactionStatus.Available => transactions.Where(transaction => transaction.CancelledAt == null),
            TransactionStatus.Cancelled => transactions.Where(transaction => transaction.CancelledAt != null),
            _ => transactions
        };
        var totalCount = await transactions.CountAsync();
        var now = DateTime.UtcNow;
        var pageRows = await transactions.OrderByDescending(transaction => transaction.SubmittedAt)
            .ThenBy(transaction => transaction.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new
            {
                t.Id, t.Amount, t.SubmittedAt, t.AdministratorId, t.CancelledByAdministratorId, t.CancelledAt,
                t.Kind, t.PurchaseId, t.EntityId, t.GiftCardId,
                Item = _dbContext.Purchases.Where(p => p.Id == t.PurchaseId)
                    .SelectMany(p => p.Items.Where(i => i.EntityId == t.EntityId)
                        .Select(i => new { i.Id, i.Name, i.Price, i.Refunded, p.PurchasedAt })).SingleOrDefault()
            }).ToListAsync();
        var ids = pageRows.Where(t => t.Item != null).Select(t => t.Item!.Id).ToList();
        var requests = await _dbContext.RefundRequests.Where(r => ids.Contains(r.PurchaseItemId))
            .Select(r => new { r.Id, r.PurchaseItemId, r.Status }).ToListAsync();
        var blocking = requests.Where(r => RefundPolicy.BlocksRequest(r.Status))
            .ToDictionary(r => r.PurchaseItemId, r => (Guid?)r.Id);
        var items = pageRows.Select(t =>
        {
            var requestId = t.Item is null ? null : blocking.GetValueOrDefault(t.Item.Id);
            var reason = t.Kind == TransactionKind.Purchase && t.Item is not null
                ? RefundPolicy.UnavailableReason(t.Item.PurchasedAt, t.Item.Price, t.Item.Refunded, requestId.HasValue, now)
                : null;
            return new WalletTransactionDto(t.Id, t.Amount, t.SubmittedAt, t.AdministratorId,
                WalletTransaction.GetStatus(t.CancelledAt), t.CancelledByAdministratorId, t.CancelledAt,
                t.Kind, t.PurchaseId, t.EntityId, t.GiftCardId, t.Item?.Name, t.Item?.Id, requestId, reason);
        }).ToList();
        return new PageResult<WalletTransactionDto>(items, totalCount);
    }
}
