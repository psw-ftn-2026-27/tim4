using Payment.Application.Discounts;
using Payment.Application.PriceAlertLists;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Domain.Discounts;
using Payment.Domain.PriceAlertLists;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.PriceAlerts;

public sealed class PriceAlertsService
{
    private readonly IPriceAlertListRepository _lists;
    private readonly IProductRepository _products;
    private readonly IDiscountRepository _discounts;
    private readonly IPurchaseRepository _purchases;
    private readonly PriceAlertSetting _priceAlertSetting;
    private readonly IUnitOfWork _unitOfWork;

    public PriceAlertsService(IPriceAlertListRepository lists, IProductRepository products,
        IDiscountRepository discounts, IPurchaseRepository purchases, PriceAlertSetting priceAlertSetting,
        IUnitOfWork unitOfWork)
    {
        _lists = lists;
        _products = products;
        _discounts = discounts;
        _purchases = purchases;
        _priceAlertSetting = priceAlertSetting;
        _unitOfWork = unitOfWork;
    }

    public async Task SetAlertAsync(Guid buyerId, SetPriceAlertDto dto)
    {
        var now = DateTime.UtcNow;
        var list = await _lists.GetByBuyerAsync(buyerId);
        if (list is null)
        {
            list = new PriceAlertList(buyerId);
            _lists.Add(list);
        }
        var product = await _products.GetByEntityIdAsync(dto.EntityId);
        var activeDiscount = await FindActiveDiscountAsync(product, now);
        var owned = await _purchases.GetByContentAsync(buyerId, [dto.EntityId]);
        _priceAlertSetting.SetAlert(list, product, activeDiscount, owned.Count > 0, dto.TargetPrice, now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeTargetPriceAsync(Guid buyerId, Guid alertId, ChangeTargetPriceDto dto)
    {
        var list = await GetListAsync(buyerId);
        var alert = list.GetActiveAlert(alertId);
        var product = (await _products.GetByIdsAsync([alert.ProductId])).Single();
        var activeDiscount = await FindActiveDiscountAsync(product, DateTime.UtcNow);
        list.ChangeTargetPrice(alertId, dto.TargetPrice,
            _priceAlertSetting.CalculateEffectivePrice(product, activeDiscount));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveAlertAsync(Guid buyerId, Guid alertId)
    {
        var list = await GetListAsync(buyerId);
        list.RemoveAlert(alertId);
        await _unitOfWork.SaveChangesAsync();
    }

    // A product that is not on offer has no discounts; PriceAlertSetting rejects it.
    private async Task<Discount?> FindActiveDiscountAsync(Product? product, DateTime now)
    {
        if (product is null) return null;
        var discounts = await _discounts.GetByProductIdsAsync([product.Id]);
        return _priceAlertSetting.FindActiveDiscount(product, discounts, now);
    }

    private async Task<PriceAlertList> GetListAsync(Guid buyerId) => await _lists.GetByBuyerAsync(buyerId)
        ?? throw new NotFoundException("Obaveštenje ne postoji.");
}
