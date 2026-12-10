using Payment.Application.Refunds;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.Refund;

public sealed class RefundQueries
{
    private readonly IRefundRequestReadRepository _requests;
    private readonly ITourExecutionLookup _tourExecutions;

    public RefundQueries(IRefundRequestReadRepository requests, ITourExecutionLookup tourExecutions)
    {
        _requests = requests;
        _tourExecutions = tourExecutions;
    }

    public async Task<RefundFormDto> GetRefundFormAsync(Guid userId, Guid purchaseId, Guid itemId)
    {
        var form = await _requests.GetFormAsync(userId, purchaseId, itemId, DateTime.UtcNow)
            ?? throw new NotFoundException("Kupljena stavka ne postoji.");
        var started = await _tourExecutions.HasEverStartedAsync(userId, form.EntityId);
        return form with
        {
            PersonalCircumstancesAvailable = started == false,
            PersonalCircumstancesUnavailableReason = started switch
            {
                true => "Tura je vec zapoceta.",
                null => "Provera pocetka ture trenutno nije dostupna.",
                _ => null
            }
        };
    }

    public Task<PageResult<RefundSummaryDto>> GetMyRefundRequestsAsync(Guid userId, int page, int pageSize) =>
        _requests.GetByBuyerAsync(userId, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

    public async Task<RefundRequestDto> GetRefundRequestAsync(Guid userId, Guid requestId) =>
        await _requests.GetOwnedAsync(userId, requestId) ?? throw new NotFoundException("Zahtev ne postoji.");
}
