import { httpResource } from '@angular/common/http';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDate, formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { RefundRiskDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-buyer-refund-risk',
  imports: [RouterLink],
  templateUrl: './buyer-refund-risk.html',
  styleUrl: './buyer-refund-risk.scss',
})
export class BuyerRefundRisk {
  readonly buyerId = input.required<string>();
  protected readonly risk = httpResource<RefundRiskDto>(() => `/api/payment/refunds/analytics/buyers/${this.buyerId()}/risk`);
  protected readonly number = formatNumber;
  protected readonly date = formatDate;
  protected readonly dateTime = formatDateTime;
  protected readonly serverMessage = serverMessage;
}
