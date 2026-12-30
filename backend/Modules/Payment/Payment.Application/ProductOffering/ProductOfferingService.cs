using Notifications.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlertLists;
using Payment.Application.PriceHistory;
using Payment.Application.Products;
using Payment.Domain.PriceAlertLists;
using Payment.Domain.PriceHistory;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.ProductOffering;

public sealed class ProductOfferingService
{
    private readonly IProductRepository _productRepository;
    private readonly IDiscountRepository _discounts;
    private readonly IPriceAlertListRepository _priceAlertLists;
    private readonly IPriceHistoryEntryRepository _priceHistory;
    private readonly PriceAlertSetting _priceAlertSetting;
    private readonly INotificationsApi _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public ProductOfferingService(IProductRepository productRepository, IDiscountRepository discounts,
        IPriceAlertListRepository priceAlertLists, IPriceHistoryEntryRepository priceHistory,
        PriceAlertSetting priceAlertSetting, INotificationsApi notifications, IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _discounts = discounts;
        _priceAlertLists = priceAlertLists;
        _priceHistory = priceHistory;
        _priceAlertSetting = priceAlertSetting;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task CreateProductAsync(CreateProductDto dto)
    {
        var product = new Product(dto.EntityId, dto.Name, dto.OwnerId, dto.Price);
        var existing = await _productRepository.GetByEntityIdAsync(dto.EntityId);
        if (existing is not null)
        {
            existing.EnsureSameOffer(product);
            return;
        }

        _productRepository.Add(product);
        _priceHistory.Add(new PriceHistoryEntry(product.Id, product.Price, product.Price, null,
            PriceChangeReason.RegularPriceChanged, DateTime.UtcNow));
        await _unitOfWork.SaveChangesAsync();
    }

    // Alerts are checked on every change: an alert stays active only while its target is not above the current
    // price, so a price that rose triggers none of them.
    public async Task UpdateProductPriceAsync(Guid entityId, Guid ownerId, long price)
    {
        var product = await _productRepository.GetByEntityIdAsync(entityId)
            ?? throw new NotFoundException("Proizvod ne postoji.");
        product.ChangePrice(ownerId, price);
        var now = DateTime.UtcNow;
        var discounts = await _discounts.GetByProductIdsAsync([product.Id]);
        var activeDiscount = _priceAlertSetting.FindActiveDiscount(product, discounts, now);
        var effectivePrice = _priceAlertSetting.CalculateEffectivePrice(product, activeDiscount);
        _priceHistory.Add(new PriceHistoryEntry(product.Id, product.Price, effectivePrice, activeDiscount?.Percent,
            PriceChangeReason.RegularPriceChanged, now));
        var lists = await _priceAlertLists.GetForPriceDropAsync([product.Id]);
        foreach (var list in lists) list.DeactivateForPriceDrop(product.Id, effectivePrice);
        await _unitOfWork.SaveChangesAsync();

        foreach (var list in lists)
        {
            foreach (var alert in list.AlertsAwaitingNotification.Where(alert => alert.ProductId == product.Id))
            {
                await _notifications.SendAsync(list.BuyerId, NotificationType.Payment, "Cena je pala",
                    $"Proizvod „{product.Name}“ sada košta {effectivePrice} EC, manje od cene koju ste zadali.",
                    $"/exploration/tours/{product.EntityId}");
                list.MarkNotified(alert.Id, now);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}
