using Exploration.Contracts;
using Identity.Contracts;
using Payment.Application.Refunds;
using Payment.Application.Purchases;
using Payment.Domain.Refunds;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.RefundAdministration;

public sealed class RefundAdministrationQueries
{
    private readonly IRefundRequestReadRepository _reads;
    private readonly IRefundRequestRepository _requests;
    private readonly IIdentityApi _identity;
    private readonly IExplorationApi _exploration;
    private readonly IPurchaseReadRepository _purchases;

    public RefundAdministrationQueries(IRefundRequestReadRepository reads, IRefundRequestRepository requests,
        IIdentityApi identity, IExplorationApi exploration, IPurchaseReadRepository purchases)
    {
        _reads = reads;
        _requests = requests;
        _identity = identity;
        _exploration = exploration;
        _purchases = purchases;
    }

    public async Task<PageResult<AdminRefundSummaryDto>> GetRefundRequestsAsync(int page, int pageSize)
    {
        var result = await _reads.GetAllAsync(Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
        var users = await _identity.GetExplorersByIdsAsync(result.Items.Select(item => item.BuyerId).Distinct().ToList());
        return new PageResult<AdminRefundSummaryDto>(result.Items.Select(item => item with
        { BuyerEmail = users.SingleOrDefault(user => user.Id == item.BuyerId)?.Email }).ToList(), result.TotalCount);
    }

    public async Task<AdminRefundRequestDto> GetRefundRequestAsync(Guid id)
    {
        var detail = await _reads.GetByIdAsync(id) ?? throw new NotFoundException("Zahtev ne postoji.");
        // The aggregate is loaded only to derive the decision window, never to build the display.
        var request = await _requests.GetByIdAsync(id) ?? throw new NotFoundException("Zahtev ne postoji.");
        var users = await _identity.GetExplorersByIdsAsync([request.BuyerId]);
        bool? started = null;
        if (request.Reason == RefundReason.PersonalCircumstances)
        {
            var purchase = await _purchases.GetCompletedAsync(request.BuyerId, request.PurchaseId)
                ?? throw new NotFoundException("Kupovina ne postoji.");
            var entityId = purchase.Items.Single(item => item.Id == request.PurchaseItemId).EntityId;
            started = await _exploration.HasEverStartedTourAsync(request.BuyerId, entityId);
        }
        var unavailable = started == true
            ? "Kupac je započeo turu. Kontaktirajte ga radi razjašnjenja. Povraćaj po ovom osnovu nije moguć." : null;
        return new AdminRefundRequestDto(detail, request.BuyerId, users.SingleOrDefault()?.Email,
            request.CanDecideAt(DateTime.UtcNow), started, unavailable);
    }
}
