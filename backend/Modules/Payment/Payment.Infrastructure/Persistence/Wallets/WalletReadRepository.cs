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
        var items = await transactions.OrderByDescending(transaction => transaction.SubmittedAt)
            .ThenBy(transaction => transaction.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(transaction => new WalletTransactionDto(
                transaction.Id, transaction.Amount, transaction.SubmittedAt, transaction.AdministratorId,
                WalletTransaction.GetStatus(transaction.CancelledAt),
                transaction.CancelledByAdministratorId, transaction.CancelledAt,
                transaction.Kind, transaction.PurchaseId, transaction.EntityId, transaction.GiftCardId,
                _dbContext.Purchases.Where(purchase => purchase.Id == transaction.PurchaseId)
                    .SelectMany(purchase => purchase.Items).Where(item => item.EntityId == transaction.EntityId)
                    .Select(item => item.Name).SingleOrDefault(),
                _dbContext.Purchases.Where(purchase => purchase.Id == transaction.PurchaseId)
                    .SelectMany(purchase => purchase.Items).Where(item => item.EntityId == transaction.EntityId)
                    .Select(item => (Guid?)item.Id).SingleOrDefault(),
                _dbContext.RefundRequests.Where(request => request.PurchaseId == transaction.PurchaseId
                    && request.Status != RefundStatus.Rejected
                    && _dbContext.Purchases.Where(purchase => purchase.Id == request.PurchaseId)
                        .SelectMany(purchase => purchase.Items).Any(item => item.Id == request.PurchaseItemId
                            && item.EntityId == transaction.EntityId))
                    .Select(request => (Guid?)request.Id).SingleOrDefault(),
                transaction.Kind != TransactionKind.Purchase ? null
                    : transaction.Amount == 0 ? "Za stavku bez placenih EC nije moguc povracaj."
                    : transaction.SubmittedAt.AddDays(7) < now ? "Rok za povracaj je istekao." : null))
            .ToListAsync();

        return new PageResult<WalletTransactionDto>(items, totalCount);
    }
}
