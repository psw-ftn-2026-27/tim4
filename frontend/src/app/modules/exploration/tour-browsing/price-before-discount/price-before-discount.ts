import { Component, input } from '@angular/core';

// What stands before the price of a discounted tour: the crossed-out regular price and the percent.
// The pages show it only when the tour has a discount percent, and write the price that applies
// now right after it.
@Component({
  selector: 'app-price-before-discount',
  styleUrl: './price-before-discount.scss',
  templateUrl: './price-before-discount.html',
})
export class PriceBeforeDiscount {
  readonly regularPrice = input.required<number | null>();
  readonly discountPercent = input.required<number | null>();
}
