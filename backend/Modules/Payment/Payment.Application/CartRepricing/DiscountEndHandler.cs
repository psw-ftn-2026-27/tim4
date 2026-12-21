using Jobs.Contracts;

namespace Payment.Application.CartRepricing;

// Runs when a discount ends; the job's key is the discount ID.
public sealed class DiscountEndHandler : IJobHandler
{
    public const string EndKind = "payment.popust-kraj";

    private readonly CartRepricingService _cartRepricing;

    public DiscountEndHandler(CartRepricingService cartRepricing)
    {
        _cartRepricing = cartRepricing;
    }

    public string Kind => EndKind;

    public Task RunAsync(string key, string payload) => _cartRepricing.RecalculateCartsAsync(Guid.Parse(key));
}
