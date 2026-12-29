import { Component, computed, input } from '@angular/core';
import { formatDate, formatNumber } from '../../../../shared/util/format';
import { DiscountPeriodDto, PriceHistoryPointDto } from '../../api/payment-api-types';

const DAYS = 90;
const DAY_IN_MILLISECONDS = 24 * 60 * 60 * 1000;

// The drawing area in SVG units; the SVG scales to the card's width.
const WIDTH = 600;
const HEIGHT = 180;
const LEFT = 56;
const RIGHT = 592;
const TOP = 12;
const BOTTOM = 156;

// The price over the last 90 days, drawn by hand: the paid price as a step line, the discount
// periods as shaded bands and the target price as a dashed line.
@Component({
  selector: 'app-price-history-chart',
  styleUrl: './price-history-chart.scss',
  templateUrl: './price-history-chart.html',
})
export class PriceHistoryChart {
  readonly history = input.required<PriceHistoryPointDto[]>();
  readonly discountPeriods = input.required<DiscountPeriodDto[]>();
  readonly currentPrice = input.required<number>();
  readonly targetPrice = input.required<number>();

  protected readonly width = WIDTH;
  protected readonly height = HEIGHT;
  protected readonly left = LEFT;
  protected readonly right = RIGHT;
  protected readonly top = TOP;
  protected readonly bottom = BOTTOM;

  // The window starts at midnight UTC 90 days ago, as on the server, and ends now.
  private readonly end = Date.now();
  private readonly start = Date.UTC(
    new Date(this.end).getUTCFullYear(),
    new Date(this.end).getUTCMonth(),
    new Date(this.end).getUTCDate() - DAYS,
  );
  protected readonly startLabel = formatDate(new Date(this.start).toISOString());

  // One line under every chart, so cards side by side stay the same height.
  protected readonly summary = computed(() => {
    if (this.history().length === 0) {
      return 'Cena se nije menjala u poslednjih 90 dana.';
    }
    const lowest = Math.min(
      this.currentPrice(),
      ...this.history().map((point) => point.effectivePrice),
    );
    return `Najniža cena u poslednjih 90 dana: ${formatNumber(lowest)} EC.`;
  });

  // The price axis covers only the prices shown, with some room above and below, so a drop is
  // easy to see; it never goes below zero.
  private readonly scale = computed(() => {
    const prices = [
      this.currentPrice(),
      this.targetPrice(),
      ...this.history().map((point) => point.effectivePrice),
    ];
    const lowest = Math.min(...prices);
    const highest = Math.max(...prices);
    const room = Math.max((highest - lowest) * 0.25, highest * 0.05, 1);
    return { min: Math.max(lowest - room, 0), max: highest + room };
  });

  // The two prices written on the axis: the highest and the lowest price drawn.
  protected readonly axisLabels = computed(() => {
    const prices = [
      this.currentPrice(),
      this.targetPrice(),
      ...this.history().map((point) => point.effectivePrice),
    ];
    return [Math.max(...prices), Math.min(...prices)].map((price) => ({
      y: this.y(price),
      text: formatNumber(price),
    }));
  });

  protected readonly todayY = computed(() => this.y(this.currentPrice()));

  // Without a change in 90 days the price is flat across the window; otherwise the line starts
  // at the first recorded point, keeps each price until the next one and ends at today's price.
  protected readonly pricePath = computed(() => {
    const points = [...this.history()].sort(
      (a, b) => Date.parse(a.recordedAt) - Date.parse(b.recordedAt),
    );
    const endY = this.y(this.currentPrice());
    if (points.length === 0) {
      return `M ${LEFT} ${endY} H ${RIGHT}`;
    }
    let path = `M ${this.x(Date.parse(points[0].recordedAt))} ${this.y(points[0].effectivePrice)}`;
    for (const point of points.slice(1)) {
      path += ` H ${this.x(Date.parse(point.recordedAt))} V ${this.y(point.effectivePrice)}`;
    }
    return `${path} H ${RIGHT} V ${endY}`;
  });

  // A discount takes whole days, so its band ends at midnight after its last day.
  protected readonly discountBands = computed(() =>
    this.discountPeriods().map((period) => {
      const from = this.x(Date.parse(`${period.firstDay}T00:00:00Z`));
      const to = this.x(Date.parse(`${period.lastDay}T00:00:00Z`) + DAY_IN_MILLISECONDS);
      return { x: from, width: Math.max(to - from, 1) };
    }),
  );

  protected readonly targetY = computed(() => this.y(this.targetPrice()));
  protected readonly targetLabel = computed(
    () => `Zadata cena ${formatNumber(this.targetPrice())} EC`,
  );
  protected readonly description = computed(
    () =>
      `Cena od ${this.startLabel} do danas. Trenutna cena ${formatNumber(this.currentPrice())} EC, ` +
      `zadata cena ${formatNumber(this.targetPrice())} EC, ` +
      `broj perioda popusta: ${this.discountPeriods().length}.`,
  );

  // Moments outside the window are drawn at its edge.
  private x(time: number): number {
    const share = (time - this.start) / (this.end - this.start);
    return LEFT + Math.min(Math.max(share, 0), 1) * (RIGHT - LEFT);
  }

  private y(price: number): number {
    const { min, max } = this.scale();
    return BOTTOM - ((price - min) / (max - min)) * (BOTTOM - TOP);
  }
}
