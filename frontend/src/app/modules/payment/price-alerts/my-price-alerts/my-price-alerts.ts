import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { form, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { PriceAlertDto, PriceAlertFormDto } from '../../api/payment-api-types';
import { PriceAlerts } from '../price-alerts';
import { PriceHistoryChart } from '../price-history-chart/price-history-chart';
import { TargetPriceForm, TargetPriceFormValue } from '../target-price-form/target-price-form';

const EMPTY_TARGET_PRICE: TargetPriceFormValue = { targetPrice: null };

// A server error that belongs to one card: shown next to its buttons.
interface CardError {
  alertId: string;
  message: string;
}

@Component({
  imports: [PriceHistoryChart, RouterLink, TargetPriceForm],
  selector: 'app-my-price-alerts',
  styleUrl: './my-price-alerts.scss',
  templateUrl: './my-price-alerts.html',
})
export class MyPriceAlerts {
  // The tour page links here with ?entityId=…; without it the page shows only the list.
  readonly entityId = input<string>();
  private readonly priceAlerts = inject(PriceAlerts);

  protected readonly alerts = httpResource<PriceAlertDto[]>(() => '/api/payment/price-alerts');
  protected readonly product = httpResource<PriceAlertFormDto>(() => {
    const entityId = this.entityId();
    return entityId ? `/api/payment/price-alerts/form?entityId=${entityId}` : undefined;
  });

  // The form on top: a new alert for the product, or a change of its existing one.
  protected readonly topForm = form(
    signal<TargetPriceFormValue>({ ...EMPTY_TARGET_PRICE }),
    (path) => {
      required(path.targetPrice, { message: 'Unesite zadatu cenu.' });
      min(path.targetPrice, 1, { message: 'Zadata cena mora biti veća od 0.' });
      validate(path.targetPrice, ({ value }) => {
        const currentPrice = this.product.hasValue() ? this.product.value().currentPrice : null;
        return lessThanCurrent(value(), currentPrice);
      });
    },
  );
  // The form of the expanded card.
  protected readonly cardForm = form(
    signal<TargetPriceFormValue>({ ...EMPTY_TARGET_PRICE }),
    (path) => {
      required(path.targetPrice, { message: 'Unesite zadatu cenu.' });
      min(path.targetPrice, 1, { message: 'Zadata cena mora biti veća od 0.' });
      validate(path.targetPrice, ({ value }) =>
        lessThanCurrent(value(), this.editing()?.currentPrice ?? null),
      );
    },
  );

  // With an existing alert the top shows a summary first and the form only after "Izmeni".
  protected readonly topEditing = signal(false);
  protected readonly showTopForm = computed(
    () =>
      (this.product.hasValue() && this.product.value().existingAlert === null) ||
      this.topEditing(),
  );

  private readonly editingId = signal<string | null>(null);
  // The edited alert is looked up in the loaded list. When a reload shows it is no longer active,
  // the card and its form go away by themselves.
  protected readonly editing = computed(
    () =>
      (this.alerts.hasValue() &&
        this.alerts.value().find((alert) => alert.id === this.editingId())) ||
      null,
  );
  // The alert whose deletion waits for confirmation on its card.
  protected readonly confirmingId = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly topError = signal<string | null>(null);
  protected readonly cardError = signal<CardError | null>(null);
  // A card that is gone after the reload leaves its message on top of the page.
  protected readonly pageError = computed(() => {
    const error = this.cardError();
    const shown =
      this.alerts.hasValue() && this.alerts.value().some((alert) => alert.id === error?.alertId);
    return error !== null && !shown ? error.message : null;
  });

  protected readonly number = formatNumber;
  protected readonly serverMessage = serverMessage;

  protected cardErrorOf(alert: PriceAlertDto): string | null {
    const error = this.cardError();
    return error?.alertId === alert.id ? error.message : null;
  }

  protected startTopEdit(): void {
    const existing = this.product.hasValue() ? this.product.value().existingAlert : null;
    if (!existing) {
      return;
    }
    this.closeCard();
    this.clearMessages();
    this.topForm().reset({ targetPrice: existing.targetPrice });
    this.topEditing.set(true);
  }

  protected cancelTopEdit(): void {
    this.topEditing.set(false);
    this.topError.set(null);
  }

  protected openEdit(alert: PriceAlertDto): void {
    this.closeCard();
    this.clearMessages();
    this.cardForm().reset({ targetPrice: alert.targetPrice });
    this.editingId.set(alert.id);
  }

  protected askToConfirm(alert: PriceAlertDto): void {
    this.closeCard();
    this.clearMessages();
    this.confirmingId.set(alert.id);
  }

  protected closeCard(): void {
    this.editingId.set(null);
    this.confirmingId.set(null);
    this.cardError.set(null);
  }

  protected reload(): void {
    this.alerts.reload();
    this.product.reload();
  }

  protected async saveTop(): Promise<void> {
    const product = this.product.hasValue() ? this.product.value() : undefined;
    const targetPrice = this.topForm.targetPrice().value();
    if (!product || targetPrice === null || this.pending()) {
      return;
    }
    const existing = product.existingAlert;
    this.pending.set(true);
    this.clearMessages();
    try {
      if (existing === null) {
        await this.priceAlerts.setAlert({ entityId: product.entityId, targetPrice });
      } else {
        await this.priceAlerts.changeTargetPrice(existing.id, { targetPrice });
      }
      this.topEditing.set(false);
      this.topForm().reset({ ...EMPTY_TARGET_PRICE });
      this.notice.set(
        existing === null ? 'Obaveštenje o ceni je postavljeno.' : 'Zadata cena je izmenjena.',
      );
    } catch (failure) {
      this.topError.set(serverMessage(failure, 'Obaveštenje nije sačuvano. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
      this.reload();
    }
  }

  protected async saveCard(): Promise<void> {
    const alert = this.editing();
    const targetPrice = this.cardForm.targetPrice().value();
    if (alert === null || targetPrice === null || this.pending()) {
      return;
    }
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.priceAlerts.changeTargetPrice(alert.id, { targetPrice });
      this.editingId.set(null);
      this.notice.set('Zadata cena je izmenjena.');
    } catch (failure) {
      this.cardError.set({
        alertId: alert.id,
        message: serverMessage(failure, 'Zadata cena nije izmenjena. Pokušajte ponovo.'),
      });
    } finally {
      this.pending.set(false);
      this.reload();
    }
  }

  protected async remove(alert: PriceAlertDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.priceAlerts.removeAlert(alert.id);
      this.confirmingId.set(null);
      this.notice.set('Obaveštenje o ceni je obrisano.');
    } catch (failure) {
      this.cardError.set({
        alertId: alert.id,
        message: serverMessage(failure, 'Obaveštenje nije obrisano. Pokušajte ponovo.'),
      });
    } finally {
      this.pending.set(false);
      this.reload();
    }
  }

  private clearMessages(): void {
    this.notice.set(null);
    this.topError.set(null);
    this.cardError.set(null);
  }
}

// P2 on the client: the target price is a whole number below the shown current price.
function lessThanCurrent(value: number | null, currentPrice: number | null) {
  if (value === null) {
    return undefined;
  }
  if (!Number.isInteger(value)) {
    return { kind: 'integer', message: 'Zadata cena mora biti ceo broj EC.' };
  }
  if (currentPrice !== null && value >= currentPrice) {
    return {
      kind: 'belowCurrent',
      message: `Zadata cena mora biti manja od trenutne cene (${formatNumber(currentPrice)} EC).`,
    };
  }
  return undefined;
}
