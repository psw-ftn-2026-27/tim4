import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';

export interface TargetPriceFormValue {
  targetPrice: number | null;
}

// The one field of a price alert, on top of the page and in an expanded card. The page owns the
// form() with its rules and sends the command.
@Component({
  imports: [FormField],
  selector: 'app-target-price-form',
  styleUrl: './target-price-form.scss',
  templateUrl: './target-price-form.html',
})
export class TargetPriceForm {
  readonly fields = input.required<FieldTree<TargetPriceFormValue>>();
  // Each form on the page needs its own id, so the label points to its own input.
  readonly fieldId = input.required<string>();
  readonly submitLabel = input('Sačuvaj');
  readonly cancellable = input(true);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  // Any edit of the field, so the page can drop the server's answer to the previous value.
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
