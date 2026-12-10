import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { RefundReason, RefundStatus, RefundSummaryDto } from '../../api/payment-api-types';

export const REFUND_REASONS: Record<RefundReason, string> = {
  ContentMismatch: 'Sadržaj ne odgovara opisu',
  TourCannotBeCompleted: 'Turu nije moguće završiti',
  TechnicalProblem: 'Tehnički problem',
  PersonalCircumstances: 'Lične okolnosti',
};
export const REFUND_STATUSES: Record<RefundStatus, { label: string; badge: string }> = {
  Pending: { label: 'Na čekanju', badge: 'badge badge--draft' },
  Approved: { label: 'Odobren', badge: 'badge badge--success' },
  Rejected: { label: 'Odbijen', badge: 'badge badge--failed' },
};

@Component({
  selector: 'app-my-refund-requests',
  imports: [RouterLink],
  templateUrl: './my-refund-requests.html',
  styleUrl: './my-refund-requests.scss',
})
export class MyRefundRequests {
  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly requests = httpResource<PageResult<RefundSummaryDto>>(
    () => `/api/payment/refunds?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  protected readonly pageCount = computed(() =>
    this.requests.hasValue()
      ? Math.max(1, Math.ceil(this.requests.value().totalCount / this.pageSize))
      : 1,
  );
  protected readonly reasons = REFUND_REASONS;
  protected readonly statuses = REFUND_STATUSES;
  protected readonly dateTime = formatDateTime;
  protected readonly number = formatNumber;
  protected readonly serverMessage = serverMessage;

  protected changePage(change: number): void {
    const next = this.page() + change;
    if (next >= 1 && next <= this.pageCount()) {
      this.page.set(next);
    }
  }
}
