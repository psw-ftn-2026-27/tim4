using Exploration.Contracts;
using Payment.Application.Purchases;
using Payment.Application.Refunds;
using Payment.Application.Wallets;
using Payment.Domain.Refunds;
using Shared.Domain.Exceptions;

namespace Payment.Application.RefundAdministration;

public sealed class RefundAdministrationService
{
    private readonly IRefundRequestRepository _requests;
    private readonly IPurchaseRepository _purchases;
    private readonly IWalletRepository _wallets;
    private readonly IExplorationApi _exploration;
    private readonly RefundApproval _approval;
    private readonly IUnitOfWork _unitOfWork;

    public RefundAdministrationService(IRefundRequestRepository requests, IPurchaseRepository purchases,
        IWalletRepository wallets, IExplorationApi exploration, RefundApproval approval, IUnitOfWork unitOfWork)
    {
        _requests = requests;
        _purchases = purchases;
        _wallets = wallets;
        _exploration = exploration;
        _approval = approval;
        _unitOfWork = unitOfWork;
    }

    public async Task ApproveRefundAsync(Guid administratorId, Guid id, RefundDecisionDto dto)
    {
        var request = await GetAsync(id);
        var purchase = await _purchases.GetOwnedAsync(request.BuyerId, request.PurchaseId)
            ?? throw new NotFoundException("Kupovina ne postoji.");
        var wallet = await _wallets.GetByUserIdAsync(request.BuyerId)
            ?? throw new NotFoundException("Novcanik kupca ne postoji.");
        var item = purchase.GetItemForRefund(request.BuyerId, request.PurchaseItemId);
        bool? started = request.Reason == RefundReason.PersonalCircumstances
            ? await _exploration.HasEverStartedTourAsync(request.BuyerId, item.EntityId) : null;
        _approval.Approve(request, purchase, wallet, administratorId, dto.Explanation, started, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RejectRefundAsync(Guid administratorId, Guid id, RefundDecisionDto dto)
    {
        var request = await GetAsync(id);
        request.RecordDecision(administratorId, RefundStatus.Rejected, dto.Explanation, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AskForRefundClarificationAsync(Guid administratorId, Guid id, RefundClarificationDto dto)
    {
        var request = await GetAsync(id);
        request.AskForClarification(administratorId, dto.Content, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<RefundRequest> GetAsync(Guid id) => await _requests.GetByIdAsync(id)
        ?? throw new NotFoundException("Zahtev ne postoji.");
}
