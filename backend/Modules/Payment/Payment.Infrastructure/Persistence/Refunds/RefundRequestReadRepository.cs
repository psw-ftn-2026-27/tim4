using Microsoft.EntityFrameworkCore;
using Payment.Application.Refund;
using Payment.Application.Refunds;
using Payment.Domain.Refunds;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Refunds;

internal sealed class RefundRequestReadRepository : IRefundRequestReadRepository
{
    private readonly PaymentDbContext _context;

    public RefundRequestReadRepository(PaymentDbContext context) { _context = context; }

    public async Task<RefundFormDto?> GetFormAsync(Guid userId, Guid purchaseId, Guid itemId, DateTime now)
    {
        var item = await _context.Purchases.Where(purchase => purchase.Id == purchaseId && purchase.UserId == userId)
            .SelectMany(purchase => purchase.Items.Where(item => item.Id == itemId)
                .Select(item => new { purchase.Id, purchase.PurchasedAt, ItemId = item.Id, item.EntityId, item.Name, item.Price }))
            .SingleOrDefaultAsync();
        if (item is null) return null;
        var reserved = await _context.RefundRequests.AnyAsync(request => request.PurchaseItemId == itemId
            && request.Status != RefundStatus.Rejected);
        var deadline = item.PurchasedAt.AddDays(7);
        var reason = item.Price == 0 ? "Za stavku bez placenih EC nije moguc povracaj."
            : now > deadline ? "Rok od sedam dana za podnosenje zahteva je istekao."
            : reserved ? "Za ovu stavku vec postoji zahtev na cekanju ili odobren povracaj." : null;
        return new RefundFormDto(purchaseId, itemId, item.EntityId, item.Name, item.Price, item.PurchasedAt,
            deadline, reason is null, reason, false, null);
    }

    public async Task<PageResult<RefundSummaryDto>> GetByBuyerAsync(Guid userId, int page, int pageSize)
    {
        var query = _context.RefundRequests.Where(request => request.BuyerId == userId);
        var count = await query.CountAsync();
        var items = await query.OrderByDescending(request => request.SubmittedAt).ThenBy(request => request.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(request => new RefundSummaryDto(request.Id, request.PurchaseId, request.PurchaseItemId,
                _context.Purchases.Where(purchase => purchase.Id == request.PurchaseId).SelectMany(purchase => purchase.Items)
                    .Where(item => item.Id == request.PurchaseItemId).Select(item => item.Name).Single(),
                _context.Purchases.Where(purchase => purchase.Id == request.PurchaseId).SelectMany(purchase => purchase.Items)
                    .Where(item => item.Id == request.PurchaseItemId).Select(item => item.Price).Single(),
                request.SubmittedAt, request.Reason, request.Status)).ToListAsync();
        return new PageResult<RefundSummaryDto>(items, count);
    }

    public Task<RefundRequestDto?> GetOwnedAsync(Guid userId, Guid requestId) => _context.RefundRequests
        .Where(request => request.Id == requestId && request.BuyerId == userId)
        .Select(request => new RefundRequestDto(request.Id, request.PurchaseId, request.PurchaseItemId,
            _context.Purchases.Where(purchase => purchase.Id == request.PurchaseId).SelectMany(purchase => purchase.Items)
                .Where(item => item.Id == request.PurchaseItemId).Select(item => item.Name).Single(),
            _context.Purchases.Where(purchase => purchase.Id == request.PurchaseId).SelectMany(purchase => purchase.Items)
                .Where(item => item.Id == request.PurchaseItemId).Select(item => item.Price).Single(),
            _context.Purchases.Where(purchase => purchase.Id == request.PurchaseId).Select(purchase => purchase.PurchasedAt).Single(),
            request.SubmittedAt, request.Reason, request.Description, request.Status,
            request.DecidedBy, request.DecidedAt, request.DecisionExplanation,
            request.LastAdministratorMessageAt != null
                && request.LastAdministratorMessageAt.Value.AddHours(24) > request.PurchaseDeadline
                ? request.LastAdministratorMessageAt.Value.AddHours(24) : request.PurchaseDeadline,
            request.Messages.OrderBy(message => message.SentAt).ThenBy(message => message.Id)
                .Select(message => new RefundMessageDto(message.Id, message.Content, message.SenderId, message.SentAt)).ToList()))
        .SingleOrDefaultAsync();
}
