import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';

// One checkbox per tour the author may put on a discount.
export interface ProductChoice {
  id: string;
  name: string;
  selected: boolean;
}

export interface DiscountFormValue {
  products: ProductChoice[];
  percent: number | null;
  // Midnight UTC of the day, which is how a date input reads and writes a Date.
  firstDay: Date | null;
  lastDay: Date | null;
}

// The fields of a new discount and of a scheduled one that is being changed. The page owns the
// form() and sends the command.
@Component({
  imports: [FormField],
  selector: 'app-discount-form',
  styleUrl: './discount-form.scss',
  templateUrl: './discount-form.html',
})
export class DiscountForm {
  readonly fields = input.required<FieldTree<DiscountFormValue>>();
  readonly editing = input(false);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  // Any edit of a field, so the page can drop the server's answer to the previous values.
  readonly changed = output<void>();
  readonly save = output<void>();
  readonly cancelled = output<void>();

  protected submit(event: Event): void {
    event.preventDefault();
    const form = this.fields()();
    if (!form.valid()) {
      form.markAsTouched();
      return;
    }
    this.save.emit();
  }
}
