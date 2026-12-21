using Jobs.Contracts;

namespace Payment.Application.CartRepricing;

// Runs when a discount starts; the job's key is the discount ID.
public sealed class DiscountStartHandler : IJobHandler
{
    public const string StartKind = "payment.popust-pocetak";

    private readonly CartRepricingService _cartRepricing;

    public DiscountStartHandler(CartRepricingService cartRepricing)
    {
        _cartRepricing = cartRepricing;
    }

    public string Kind => StartKind;

    public Task RunAsync(string key, string payload) => _cartRepricing.RecalculateCartsAsync(Guid.Parse(key));
}
