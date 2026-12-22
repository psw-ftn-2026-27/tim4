import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  HuntPricingType,
  TreasureHuntDto,
  TreasureHuntStatus,
} from '../../api/games-api-types';
import { AdminTabs } from '../../quiz-authoring/admin-tabs/admin-tabs';
import { TreasureHuntAuthoring } from '../treasure-hunt-authoring';

// "Potraga" is feminine, so the hunt's states read "Objavljena", not "Objavljen" as for a quiz.
export const HUNT_STATUS_LABELS: Record<TreasureHuntStatus, { label: string; badge: string }> = {
  Draft: { label: '✎ Nacrt', badge: 'badge badge--draft' },
  Published: { label: '● Objavljena', badge: 'badge badge--published' },
  Retired: { label: '⊘ Povučena', badge: 'badge badge--retired' },
  Archived: { label: '▣ Arhivirana', badge: 'badge badge--archived' },
};

// The action whose row is open: the price form for publishing, or a confirmation for the rest.
type RowAction = 'publish' | 'retire' | 'archive' | 'delete';

// The administrator's treasure hunts in one table. Each row offers the next step of the hunt's
// lifecycle: a draft is published with a price chosen in its row, and retiring, archiving and
// deleting ask for a confirmation in the row, because none of them can be undone.
@Component({
  imports: [AdminTabs, FormField, RouterLink],
  selector: 'app-treasure-hunt-list',
  styleUrl: './treasure-hunt-list.scss',
  templateUrl: './treasure-hunt-list.html',
})
export class TreasureHuntList {
  private readonly authoring = inject(TreasureHuntAuthoring);

  protected readonly hunts = httpResource<TreasureHuntDto[]>(() => '/api/games/treasure-hunts');

  protected readonly statusLabels = HUNT_STATUS_LABELS;

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  // The row that is expanded, and for which action.
  protected readonly open = signal<{ id: string; action: RowAction } | null>(null);

  // The price of the hunt being published. Nothing is chosen at first (an empty value, because a
  // radio button cannot hold null), so the administrator decides explicitly whether the hunt is
  // free or paid.
  private readonly pricing = signal({
    pricingType: '' as HuntPricingType | '',
    amount: null as number | null,
  });
  protected readonly pricingForm = form(this.pricing, (path) => {
    required(path.pricingType, { message: 'Izaberite da li je potraga besplatna ili se plaća.' });
    // A paid hunt costs a whole number of EC above zero; a free hunt ignores the amount.
    validate(path.amount, ({ value, valueOf }) => {
      if (valueOf(path.pricingType) !== 'Paid') {
        return undefined;
      }
      const amount = value();
      return amount !== null && Number.isInteger(amount) && amount > 0
        ? undefined
        : { kind: 'wholePositive', message: 'Cena mora biti ceo broj EC veći od nule.' };
    });
  });

  protected isOpen(id: string, action: RowAction): boolean {
    const row = this.open();
    return row !== null && row.id === id && row.action === action;
  }

  protected ask(id: string, action: RowAction): void {
    this.error.set(null);
    this.notice.set(null);
    if (action === 'publish') {
      this.pricingForm().reset({ pricingType: '', amount: null });
    }
    this.open.set({ id, action });
  }

  protected cancel(): void {
    this.error.set(null);
    this.open.set(null);
  }

  protected async publish(event: Event, id: string): Promise<void> {
    event.preventDefault();
    if (!this.pricingForm().valid()) {
      this.pricingForm().markAsTouched();
      return;
    }
    const pricingType = this.pricingForm.pricingType().value();
    await this.run(
      () =>
        this.authoring.publish(id, {
          pricingType: pricingType === '' ? null : pricingType,
          // A free hunt sends no amount, even if one was typed while "Plaća se" was chosen.
          pricingAmount: pricingType === 'Paid' ? this.pricingForm.amount().value() : null,
        }),
      'Potraga je objavljena.',
      'Potraga nije objavljena.',
    );
  }

  protected retire(id: string): Promise<void> {
    return this.run(
      () => this.authoring.retire(id),
      'Potraga je povučena.',
      'Potraga nije povučena.',
    );
  }

  // Archiving also awards the badges to the hunt's best three, so on success the notice says how
  // many explorers got one: "1 istraživač", but "2 istraživača" and "5 istraživača".
  protected async archive(id: string): Promise<void> {
    let awarded = 0;
    await this.run(
      async () => {
        awarded = (await this.authoring.archive(id)).awardedBadgeCount;
      },
      'Potraga je arhivirana.',
      'Potraga nije arhivirana.',
    );
    if (awarded > 0) {
      const count = formatNumber(awarded);
      const explorers =
        awarded % 10 === 1 && awarded % 100 !== 11
          ? `Bedževe je dobio ${count} istraživač.`
          : `Bedževe je dobilo ${count} istraživača.`;
      this.notice.set(`Potraga je arhivirana. ${explorers}`);
    }
  }

  protected remove(id: string): Promise<void> {
    return this.run(
      () => this.authoring.remove(id),
      'Potraga je obrisana.',
      'Potraga nije obrisana.',
    );
  }

  // Runs one command from an open row: on success the row closes, the notice shows under the
  // header and the table reloads; on failure the row stays open with the server's message.
  private async run(command: () => Promise<void>, success: string, failure: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await command();
      this.open.set(null);
      this.notice.set(success);
      this.hunts.reload();
    } catch (problem) {
      this.error.set(serverMessage(problem, failure));
    } finally {
      this.pending.set(false);
    }
  }
}
