using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntLifecycle;

public sealed class TreasureHuntLifecycleService
{
    private readonly ITreasureHuntRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;

    public TreasureHuntLifecycleService(
        ITreasureHuntRepository repository, IUnitOfWork unitOfWork, IPaymentApi paymentApi)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
    }

    // Payment is called before the hunt is saved, so a product Payment rejects leaves the hunt a draft.
    // The call runs in Payment's own transaction; there is no atomicity across modules.
    public async Task PublishAsync(Guid id, Guid administratorId, PublishTreasureHuntDto dto)
    {
        var hunt = await GetHuntAsync(id);
        var pricing = new HuntPricing(dto.PricingType, dto.PricingAmount);

        hunt.Publish(pricing);
        if (pricing.IsPaid())
        {
            await _paymentApi.CreateProductAsync(
                new CreateProductRequest(hunt.Id, hunt.Name, administratorId, pricing.Amount!.Value));
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RetireAsync(Guid id)
    {
        var hunt = await GetHuntAsync(id);

        hunt.Retire();
        await _unitOfWork.SaveChangesAsync();
    }

    // Until the attempt aggregate exists, archiving does not check for attempts in progress (P6).
    public async Task ArchiveAsync(Guid id)
    {
        var hunt = await GetHuntAsync(id);

        hunt.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TreasureHunt> GetHuntAsync(Guid id)
    {
        return await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("Potraga ne postoji.");
    }
}
