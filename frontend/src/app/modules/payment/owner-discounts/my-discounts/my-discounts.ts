import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { form, max, maxDate, min, minDate, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { formatDate } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  DiscountStatus,
  DiscountSuccessDto,
  OwnerDiscountDto,
  OwnerProductDto,
  ProductSuccessDto,
} from '../../api/payment-api-types';
import { DiscountForm, DiscountFormValue, ProductChoice } from '../discount-form/discount-form';
import { DiscountSuccess } from '../discount-success/discount-success';
import { OwnerDiscounts } from '../owner-discounts';

const EMPTY_DISCOUNT: DiscountFormValue = {
  products: [],
  percent: null,
  firstDay: null,
  lastDay: null,
};
const MAX_DAYS = 14;
const DAY_IN_MILLISECONDS = 24 * 60 * 60 * 1000;

export const DISCOUNT_STATUS_LABELS: Record<DiscountStatus, { label: string; badge: string }> = {
  Scheduled: { label: '◷ Zakazan', badge: 'badge badge--draft' },
  Active: { label: '▶ Aktivan', badge: 'badge badge--published' },
  Finished: { label: '✓ Završen', badge: 'badge badge--success' },
};

// Midnight UTC of today. Discount dates follow UTC on the server too.
function today(): Date {
  return new Date(toDay(new Date()));
}

// The UTC day in the yyyy-mm-dd format of the API.
function toDay(date: Date): string {
  return date.toISOString().slice(0, 10);
}

@Component({
  imports: [DiscountForm, DiscountSuccess, RouterLink],
  selector: 'app-my-discounts',
  styleUrl: './my-discounts.scss',
  templateUrl: './my-discounts.html',
})
export class MyDiscounts {
  private readonly ownerDiscounts = inject(OwnerDiscounts);

  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly discounts = httpResource<PageResult<OwnerDiscountDto>>(
    () => `/api/payment/discounts?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  protected readonly products = httpResource<OwnerProductDto[]>(
    () => '/api/payment/discounts/products',
  );
  protected readonly pageCount = computed(() =>
    this.discounts.hasValue()
      ? Math.max(1, Math.ceil(this.discounts.value().totalCount / this.pageSize))
      : 1,
  );

  protected readonly discountForm = form(
    signal<DiscountFormValue>({ ...EMPTY_DISCOUNT }),
    (path) => {
      validate(path.products, ({ value }) =>
        value().some((product) => product.selected)
          ? undefined
          : { kind: 'noProducts', message: 'Izaberite bar jednu turu.' },
      );
      required(path.percent, { message: 'Unesite procenat popusta.' });
      min(path.percent, 1, { message: 'Procenat mora biti najmanje 1.' });
      max(path.percent, 99, { message: 'Procenat može biti najviše 99.' });
      validate(path.percent, ({ value }) =>
        value() !== null && !Number.isInteger(value())
          ? { kind: 'integer', message: 'Procenat mora biti ceo broj.' }
          : undefined,
      );
      required(path.firstDay, { message: 'Unesite prvi dan popusta.' });
      // The date limits also gray out the other days in the browser's calendar.
      minDate(path.firstDay, today, { message: 'Početak popusta ne može biti u prošlosti.' });
      required(path.lastDay, { message: 'Unesite poslednji dan popusta.' });
      minDate(path.lastDay, ({ valueOf }) => valueOf(path.firstDay) ?? today(), {
        message: ({ valueOf }) =>
          valueOf(path.firstDay) === null
            ? 'Kraj popusta ne može biti u prošlosti.'
            : 'Kraj popusta ne može biti pre početka.',
      });
      maxDate(
        path.lastDay,
        ({ valueOf }) => {
          const firstDay = valueOf(path.firstDay);
          // The first day counts too, so the last one is MAX_DAYS - 1 days later.
          return firstDay === null
            ? undefined
            : new Date(firstDay.getTime() + (MAX_DAYS - 1) * DAY_IN_MILLISECONDS);
        },
        { message: `Popust može da traje najviše ${MAX_DAYS} dana.` },
      );
    },
  );

  protected readonly creating = signal(false);
  private readonly editingId = signal<string | null>(null);
  // The edited discount is looked up in the loaded list, and only a scheduled one can be edited.
  // When a reload shows that it has started meanwhile, the form closes by itself.
  protected readonly editing = computed(() =>
    this.discounts.hasValue()
      ? (this.discounts
          .value()
          .items.find((item) => item.id === this.editingId() && item.status === 'Scheduled') ??
        null)
      : null,
  );
  protected readonly formOpen = computed(() => this.creating() || this.editing() !== null);
  // The discount whose deletion or early end waits for confirmation in its row.
  protected readonly confirmingId = signal<string | null>(null);

  // The finished discounts whose success panel is open, so the owner can compare them.
  private readonly openedSuccessIds = signal<string[]>([]);
  // Set by the first opened panel of a page of the list. Closing the panels keeps the loaded data.
  private readonly successNeeded = signal(false);
  // One request brings the success of every finished discount in the loaded list.
  private readonly successUrl = computed(() => {
    const finished = this.discounts.hasValue()
      ? this.discounts.value().items.filter((item) => item.status === 'Finished')
      : [];
    return this.successNeeded() && finished.length > 0
      ? `/api/payment/discounts/success?${finished.map((item) => `ids=${item.id}`).join('&')}`
      : undefined;
  });
  protected readonly success = httpResource<DiscountSuccessDto[]>(() => this.successUrl());
  protected readonly successError = computed(() => {
    const error = this.success.error();
    return error ? serverMessage(error, 'Uspeh popusta nije učitan.') : null;
  });

  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);
  private readonly listError = signal<string | null>(null);
  // A form that closed because its discount has started leaves its message on top of the page.
  protected readonly pageError = computed(
    () => this.listError() ?? (this.formOpen() ? null : this.formError()),
  );

  protected readonly statusLabels = DISCOUNT_STATUS_LABELS;

  protected productNames(discount: OwnerDiscountDto): string {
    return discount.products.map((product) => product.name).join(', ');
  }

  // Midnight without a time zone is local time, so the day stays the same in every zone.
  protected formatDay(day: string): string {
    return formatDate(`${day}T00:00`);
  }

  protected openNew(): void {
    this.closeForm();
    this.discountForm().reset({ ...EMPTY_DISCOUNT, products: this.productChoices([]) });
    this.creating.set(true);
  }

  protected openEdit(discount: OwnerDiscountDto): void {
    this.closeForm();
    this.discountForm().reset({
      products: this.productChoices(discount.products),
      percent: discount.percent,
      firstDay: new Date(discount.firstDay),
      lastDay: new Date(discount.lastDay),
    });
    this.editingId.set(discount.id);
  }

  protected closeForm(): void {
    this.creating.set(false);
    this.editingId.set(null);
    this.clearMessages();
  }

  protected askToConfirm(discount: OwnerDiscountDto): void {
    this.closeForm();
    this.confirmingId.set(discount.id);
  }

  protected toggleSuccess(discount: OwnerDiscountDto): void {
    this.successNeeded.set(true);
    this.openedSuccessIds.update((ids) =>
      ids.includes(discount.id) ? ids.filter((id) => id !== discount.id) : [...ids, discount.id],
    );
  }

  protected isSuccessOpen(discount: OwnerDiscountDto): boolean {
    return this.openedSuccessIds().includes(discount.id);
  }

  protected successOf(discount: OwnerDiscountDto): ProductSuccessDto[] {
    const discounts = this.success.hasValue() ? this.success.value() : [];
    return discounts.find((item) => item.discountId === discount.id)?.products ?? [];
  }

  protected changePage(change: number): void {
    const page = this.page() + change;
    if (page >= 1 && page <= this.pageCount()) {
      // The edited discount stays on the page that is left; a new one is not tied to a page.
      this.editingId.set(null);
      this.openedSuccessIds.set([]);
      this.successNeeded.set(false);
      this.clearMessages();
      this.page.set(page);
    }
  }

  protected reload(): void {
    this.discounts.reload();
    this.products.reload();
  }

  protected async save(): Promise<void> {
    const { products, percent, firstDay, lastDay } = this.discountForm().value();
    if (percent === null || firstDay === null || lastDay === null) {
      return;
    }
    const dto = {
      productIds: products.filter((product) => product.selected).map((product) => product.id),
      percent,
      firstDay: toDay(firstDay),
      lastDay: toDay(lastDay),
    };
    const edited = this.editing();
    this.pending.set(true);
    this.clearMessages();
    try {
      if (edited === null) {
        await this.ownerDiscounts.createDiscount(dto);
        // The discounts that start last are on page 1, so a new one is most likely there.
        this.page.set(1);
      } else {
        await this.ownerDiscounts.changeDiscount(edited.id, dto);
      }
      this.closeForm();
      this.notice.set(edited === null ? 'Popust je napravljen.' : 'Popust je izmenjen.');
    } catch (failure) {
      this.formError.set(serverMessage(failure, 'Popust nije sačuvan. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
      this.discounts.reload();
    }
  }

  protected async remove(discount: OwnerDiscountDto): Promise<void> {
    const lastOnPage = this.discounts.hasValue() && this.discounts.value().items.length === 1;
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.ownerDiscounts.deleteDiscount(discount.id);
      this.notice.set('Popust je obrisan.');
      // The last discount of a page takes the page with it; changing the page loads the list.
      if (lastOnPage && this.page() > 1) {
        this.page.update((page) => page - 1);
      }
    } catch (failure) {
      this.listError.set(serverMessage(failure, 'Popust nije obrisan. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
      this.discounts.reload();
    }
  }

  protected async endEarly(discount: OwnerDiscountDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.ownerDiscounts.endDiscountEarly(discount.id);
      this.notice.set('Popust je završen.');
    } catch (failure) {
      this.listError.set(serverMessage(failure, 'Popust nije završen. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
      this.discounts.reload();
    }
  }

  private productChoices(selected: OwnerProductDto[]): ProductChoice[] {
    return (this.products.value() ?? []).map(({ id, name }) => ({
      id,
      name,
      selected: selected.some((product) => product.id === id),
    }));
  }

  private clearMessages(): void {
    this.confirmingId.set(null);
    this.notice.set(null);
    this.formError.set(null);
    this.listError.set(null);
  }
}
