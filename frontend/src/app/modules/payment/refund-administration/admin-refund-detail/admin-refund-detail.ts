import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { AdminRefundRequestDto, RefundRiskDto } from '../../api/payment-api-types';
import { REFUND_REASONS, REFUND_STATUSES } from '../../refund/my-refund-requests/my-refund-requests';
import { RefundAdministration } from '../refund-administration';

@Component({
  selector: 'app-admin-refund-detail',
  imports: [RouterLink, FormField],
  templateUrl: './admin-refund-detail.html',
  styleUrl: './admin-refund-detail.scss',
})
export class AdminRefundDetail {
  readonly id = input.required<string>();
  private readonly commands = inject(RefundAdministration);
  protected readonly detail = httpResource<AdminRefundRequestDto>(
    () => `/api/payment/refunds/administration/${this.id()}`,
  );
  protected readonly risk = httpResource<RefundRiskDto>(() => this.detail.hasValue()
    ? `/api/payment/refunds/analytics/buyers/${this.detail.value().buyerId}/risk`
    : undefined,
  );
  protected readonly riskTone = computed(() => {
    if (!this.risk.hasValue() || this.risk.error() || this.risk.isLoading()) return 'neutral';
    const score = this.risk.value().score;
    return score === null ? 'neutral' : score > 50 ? 'red' : score >= 25 ? 'yellow' : 'green';
  });
  protected readonly message = form(signal({ content: '' }), (path) => {
    validate(path.content, ({ value }) =>
      value().trim() ? undefined : { kind: 'required', message: 'Unesite pitanje kupcu.' },
    );
  });
  protected readonly decision = form(signal({ explanation: '' }), (path) => {
    validate(path.explanation, ({ value }) =>
      value().trim() ? undefined : { kind: 'required', message: 'Unesite obrazlozenje odluke.' },
    );
  });
  protected readonly pending = signal(false);
  protected readonly confirming = signal<'approve' | 'reject' | null>(null);
  protected readonly messageError = signal<string | null>(null);
  protected readonly decisionError = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly reasons = REFUND_REASONS;
  protected readonly statuses = REFUND_STATUSES;
  protected readonly dateTime = formatDateTime;
  protected readonly number = formatNumber;
  protected readonly serverMessage = serverMessage;

  protected async send(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.message().valid()) {
      this.message().markAsTouched();
      return;
    }
    const detail = this.detail.value();
    if (this.pending() || !detail || detail.request.status !== 'Pending') return;
    this.pending.set(true);
    this.messageError.set(null);
    this.notice.set(null);
    this.confirming.set(null);
    try {
      await this.commands.askForClarification(this.id(), { content: this.message.content().value() });
      this.message().reset({ content: '' });
      this.notice.set('Pitanje je poslato kupcu.');
      this.detail.reload();
    } catch (failure) {
      this.messageError.set(serverMessage(failure, 'Poruka nije poslata. Pokusajte ponovo.'));
      this.refreshAfterConflict(failure);
    } finally {
      this.pending.set(false);
    }
  }

  protected askDecision(decision: 'approve' | 'reject'): void {
    if (!this.decision().valid()) {
      this.decision().markAsTouched();
      return;
    }
    const detail = this.detail.value();
    if (this.pending() || !detail?.canDecide ||
        (decision === 'approve' && detail.approvalUnavailableReason !== null)) return;
    this.confirming.set(decision);
    this.decisionError.set(null);
  }

  protected async decide(): Promise<void> {
    const decision = this.confirming();
    const detail = this.detail.value();
    if (this.pending() || !decision || !detail?.canDecide || !this.decision().valid() ||
        (decision === 'approve' && detail.approvalUnavailableReason !== null)) return;
    this.pending.set(true);
    this.decisionError.set(null);
    this.notice.set(null);
    try {
      const dto = { explanation: this.decision.explanation().value() };
      if (decision === 'approve') await this.commands.approve(this.id(), dto);
      else await this.commands.reject(this.id(), dto);
      this.decision().reset({ explanation: '' });
      this.confirming.set(null);
      this.notice.set(decision === 'approve' ? 'Povracaj je odobren i EC su vraceni kupcu.' : 'Zahtev je odbijen.');
      this.detail.reload();
      this.risk.reload();
    } catch (failure) {
      this.decisionError.set(serverMessage(failure, 'Odluka nije sacuvana. Pokusajte ponovo.'));
      this.confirming.set(null);
      this.refreshAfterConflict(failure);
    } finally {
      this.pending.set(false);
    }
  }

  private refreshAfterConflict(failure: unknown): void {
    if (failure instanceof HttpErrorResponse && (failure.status === 409 || failure.status === 400)) {
      this.detail.reload();
      this.risk.reload();
    }
  }
}
