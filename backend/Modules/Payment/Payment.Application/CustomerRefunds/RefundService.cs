using Exploration.Contracts;
using Payment.Application.Purchases;
using Payment.Application.Refunds;
using Payment.Domain.Refunds;
using Shared.Domain.Exceptions;

namespace Payment.Application.CustomerRefunds;

public sealed class RefundService
{
    private readonly IPurchaseRepository _purchases;
    private readonly IRefundRequestRepository _requests;
    private readonly IExplorationApi _exploration;
    private readonly RefundRequesting _requesting;
    private readonly IUnitOfWork _unitOfWork;

    public RefundService(IPurchaseRepository purchases, IRefundRequestRepository requests,
        IExplorationApi exploration, RefundRequesting requesting, IUnitOfWork unitOfWork)
    {
        _purchases = purchases;
        _requests = requests;
        _exploration = exploration;
        _requesting = requesting;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> RequestRefundAsync(Guid userId, RequestRefundDto dto)
    {
        var purchase = await _purchases.GetOwnedAsync(userId, dto.PurchaseId)
            ?? throw new NotFoundException("Kupovina ne postoji.");
        var now = DateTime.UtcNow;
        var item = purchase.GetRefundableItem(userId, dto.PurchaseItemId, now);
        var previous = await _requests.GetByItemAsync(item.Id);
        bool? started = dto.Reason == RefundReason.PersonalCircumstances
            ? await _exploration.HasEverStartedTourAsync(userId, item.EntityId) : null;
        var request = _requesting.Request(purchase, item.Id, userId, dto.Reason, dto.Description, previous, started, now);
        _requests.Add(request);
        await _unitOfWork.SaveChangesAsync();
        return request.Id;
    }

    public async Task SendRefundMessageAsync(Guid userId, Guid requestId, SendRefundMessageDto dto)
    {
        var request = await _requests.GetOwnedAsync(userId, requestId)
            ?? throw new NotFoundException("Zahtev ne postoji.");
        request.AddMessage(userId, dto.Content, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
