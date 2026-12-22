import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { FormField, form, maxDate, minDate, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { RefundStatisticsDto } from '../../api/payment-api-types';

const today = new Date(new Date().toISOString().slice(0, 10));
const firstDay = new Date(today.getTime() - 29 * 86400000);

@Component({
  selector: 'app-refund-statistics',
  imports: [RouterLink, FormField],
  templateUrl: './refund-statistics.html',
  styleUrl: './refund-statistics.scss',
})
export class RefundStatistics {
  protected readonly period = form(signal<{ from: Date | null; to: Date | null }>({ from: firstDay, to: today }), (path) => {
    required(path.from, { message: 'Izaberite početni datum.' });
    required(path.to, { message: 'Izaberite krajnji datum.' });
    minDate(path.to, ({ valueOf }) => valueOf(path.from) ?? undefined, { message: 'Kraj ne može biti pre početka.' });
    maxDate(path.to, ({ valueOf }) => {
      const from = valueOf(path.from);
      return from === null ? undefined : new Date(from.getTime() + 365 * 86400000);
    }, { message: 'Period može trajati najviše 366 dana.' });
  });
  protected readonly applied = signal({ from: firstDay.toISOString().slice(0, 10), to: today.toISOString().slice(0, 10) });
  protected readonly statistics = httpResource<RefundStatisticsDto>(() =>
    `/api/payment/refunds/analytics/statistics?from=${this.applied().from}&to=${this.applied().to}`,
  );
  protected readonly number = formatNumber;
  protected readonly serverMessage = serverMessage;

  protected show(event: Event): void {
    event.preventDefault();
    this.period.from().markAsTouched();
    this.period.to().markAsTouched();
    if (!this.period().valid()) return;
    const value = this.period().value();
    this.applied.set({ from: value.from!.toISOString().slice(0, 10), to: value.to!.toISOString().slice(0, 10) });
    this.statistics.reload();
  }
}
