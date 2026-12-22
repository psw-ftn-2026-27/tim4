import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { RefundRequestDto } from '../../api/payment-api-types';
import { REFUND_REASONS, REFUND_STATUSES } from '../my-refund-requests/my-refund-requests';
import { Refund } from '../refund';

@Component({
  selector: 'app-refund-request-detail',
  imports: [RouterLink, FormField],
  templateUrl: './refund-request-detail.html',
  styleUrl: './refund-request-detail.scss',
})
export class RefundRequestDetail {
  readonly id = input.required<string>();
  private readonly commands = inject(Refund);
  protected readonly auth = inject(Auth);
  protected readonly request = httpResource<RefundRequestDto>(
    () => `/api/payment/refunds/${this.id()}`,
  );
  protected readonly reply = form(signal({ content: '' }), (path) => {
    validate(path.content, ({ value }) =>
      value().trim() ? undefined : { kind: 'required', message: 'Unesite odgovor.' },
    );
  });
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly reasons = REFUND_REASONS;
  protected readonly statuses = REFUND_STATUSES;
  protected readonly dateTime = formatDateTime;
  protected readonly number = formatNumber;
  protected readonly serverMessage = serverMessage;

  protected canReply(request: RefundRequestDto): boolean {
    return (
      request.status === 'Pending' && Date.now() <= new Date(request.responseDeadline).getTime()
    );
  }

  protected async send(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.reply().valid()) {
      this.reply().markAsTouched();
      return;
    }
    const request = this.request.value();
    if (this.pending() || !request || !this.canReply(request)) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await this.commands.sendRefundMessage(request.id, { content: this.reply.content().value() });
      this.reply().reset({ content: '' });
      this.notice.set('Odgovor je poslat.');
      this.request.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Odgovor nije poslat. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
