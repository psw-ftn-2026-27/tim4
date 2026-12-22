import { Component, input, output } from '@angular/core';
import { formatNumber } from '../../../../shared/util/format';
import { PeriodSalesDto, ProductSuccessDto } from '../../api/payment-api-types';

// "1 prodaja", "2 prodaje", "5 prodaja"; a decimal is always "1,5 prodaja".
function salesText(value: number): string {
  const count = formatNumber(value);
  const few = /(^|[^1,])[234]$/.test(count);
  return `${count} ${few ? 'prodaje' : 'prodaja'}`;
}

// "1 dan", "2 dana", "11 dana", "21 dan"
function daysText(count: number): string {
  return `${count} ${count % 10 === 1 && count % 100 !== 11 ? 'dan' : 'dana'}`;
}

// The sales of each tour of a finished discount, during the discount and before it.
@Component({
  selector: 'app-discount-success',
  styleUrl: './discount-success.scss',
  templateUrl: './discount-success.html',
})
export class DiscountSuccess {
  readonly products = input.required<ProductSuccessDto[]>();
  readonly loading = input(false);
  readonly error = input<string | null>(null);

  readonly retry = output<void>();

  // "12 prodaja za 6 dana"
  protected totalText(sales: PeriodSalesDto): string {
    return `${salesText(sales.saleCount)} za ${daysText(sales.dayCount)}`;
  }

  // "prosečno 2 prodaje na dan"
  protected averageText(sales: PeriodSalesDto): string {
    return `prosečno ${salesText(sales.averagePerDay)} na dan`;
  }

  // "+1,5 prodaja na dan". The text and the colour both follow the rounded value.
  protected changeText(change: number): string {
    if (this.isSame(change)) {
      return 'Bez promene';
    }
    return `${change > 0 ? '+' : '−'}${salesText(Math.abs(change))} na dan`;
  }

  protected isRise(change: number): boolean {
    return change > 0 && !this.isSame(change);
  }

  protected isFall(change: number): boolean {
    return change < 0 && !this.isSame(change);
  }

  private isSame(change: number): boolean {
    return formatNumber(Math.abs(change)) === '0';
  }
}
