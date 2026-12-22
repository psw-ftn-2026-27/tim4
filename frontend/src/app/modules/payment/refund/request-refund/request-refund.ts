import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { form, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { formatDateTime, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { RefundFormDto } from '../../api/payment-api-types';
import { Refund } from '../refund';
import { RefundForm, RefundFormValue } from '../refund-form/refund-form';

@Component({
  selector: 'app-request-refund',
  imports: [RouterLink, RefundForm],
  templateUrl: './request-refund.html',
  styleUrl: './request-refund.scss',
  host: { class: 'page--narrow' },
})
export class RequestRefund {
  readonly purchaseId = input.required<string>();
  readonly purchaseItemId = input.required<string>();
  private readonly commands = inject(Refund);
  private readonly router = inject(Router);
  protected readonly item = httpResource<RefundFormDto>(
    () => `/api/payment/refunds/form/${this.purchaseId()}/${this.purchaseItemId()}`,
  );
  protected readonly fields = form(
    signal<RefundFormValue>({ reason: '', description: '' }),
    (path) => {
      required(path.reason, { message: 'Izaberite razlog povraćaja.' });
      validate(path.description, ({ value }) =>
        value().trim() ? undefined : { kind: 'required', message: 'Opišite problem.' },
      );
    },
  );
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly dateTime = formatDateTime;
  protected readonly number = formatNumber;
  protected readonly serverMessage = serverMessage;

  protected async save(): Promise<void> {
    const item = this.item.value();
    const value = this.fields().value();
    if (!item?.canRequest || this.pending() || value.reason === '' || !this.fields().valid()) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      const id = await this.commands.requestRefund({
        purchaseId: item.purchaseId,
        purchaseItemId: item.purchaseItemId,
        reason: value.reason,
        description: value.description,
      });
      await this.router.navigate(['/payment/refunds', id]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Zahtev nije podnet. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
