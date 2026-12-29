import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { MapCoordinates } from '../../../../shared/map/location-map';

export interface AlternativeFormValue {
  name: string;
  story: string;
  // Null until the author clicks the map.
  location: MapCoordinates | null;
}

// The fields of a new alternative and of one that is being changed. The page owns the form(),
// writes the place clicked on its map into it, and sends the command.
@Component({
  imports: [FormField],
  selector: 'app-alternative-form',
  styleUrl: './alternative-form.scss',
  templateUrl: './alternative-form.html',
})
export class AlternativeForm {
  readonly fields = input.required<FieldTree<AlternativeFormValue>>();
  readonly editing = input(false);
  // Outside a draft a saved alternative can no longer be changed, so the author is warned.
  readonly permanent = input(false);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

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
