import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { RefundReason } from '../../api/payment-api-types';

export interface RefundFormValue {
  reason: RefundReason | '';
  description: string;
}

@Component({
  selector: 'app-refund-form',
  imports: [FormField],
  templateUrl: './refund-form.html',
  styleUrl: './refund-form.scss',
})
export class RefundForm {
  readonly fields = input.required<FieldTree<RefundFormValue>>();
  readonly personalCircumstancesAvailable = input(false);
  readonly personalCircumstancesReason = input<string | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<void>();

  protected submit(event: Event): void {
    event.preventDefault();
    if (!this.fields()().valid()) {
      this.fields()().markAsTouched();
      return;
    }
    this.save.emit();
  }
}
