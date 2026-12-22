import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { AdminRefundSummaryDto } from '../../api/payment-api-types';
import { REFUND_REASONS, REFUND_STATUSES } from '../../refund/my-refund-requests/my-refund-requests';

@Component({
  selector: 'app-refund-requests',
  imports: [RouterLink],
  templateUrl: './refund-requests.html',
  styleUrl: './refund-requests.scss',
})
export class RefundRequests {
  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly requests = httpResource<PageResult<AdminRefundSummaryDto>>(
    () => `/api/payment/refunds/administration?page=${this.page()}&pageSize=${this.pageSize}`,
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
    if (next >= 1 && next <= this.pageCount()) this.page.set(next);
  }
}
