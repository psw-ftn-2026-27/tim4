namespace Payment.Contracts;

// Price is what a buyer pays now. DiscountPercent is null without an active discount, and then
// Price equals RegularPrice.
public sealed record PriceWithDiscount(long RegularPrice, long Price, int? DiscountPercent);
