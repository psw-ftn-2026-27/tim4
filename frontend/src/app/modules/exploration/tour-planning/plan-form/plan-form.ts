import { Component, OnInit, computed, input, output, signal } from '@angular/core';
import {
  FieldContext,
  FormField,
  form,
  max,
  min,
  required,
  validate,
} from '@angular/forms/signals';
import { formatMinutes } from '../../../../shared/util/format';
import { TransportMode, TransportTimeDto } from '../../api/exploration-api-types';
import { MONTH_NAMES } from '../../tour-authoring/availability-form/availability-form';
import { transportLabels } from '../../tour-browsing/tour-card/tour-card';

// What the tourist chose. The departure is a local clock time, such as "2027-01-02T17:00".
export interface ChosenDeparture {
  departure: string;
  transport: TransportMode;
}

const THIS_YEAR = new Date().getFullYear();
// The server accepts a departure at most five years ahead.
const LAST_YEAR = THIS_YEAR + 5;

export const WEEKDAY_NAMES = [
  'nedelja',
  'ponedeljak',
  'utorak',
  'sreda',
  'četvrtak',
  'petak',
  'subota',
];

// The date, the time and the way of travel to plan for. The date is entered as day, month and year,
// because the browser's own date field orders them by its language. Only the year is
// kept out of the past here; the server rejects any departure that has already passed.
@Component({
  imports: [FormField],
  selector: 'app-plan-form',
  styleUrl: './plan-form.scss',
  templateUrl: './plan-form.html',
})
export class PlanForm implements OnInit {
  // Only the ways of travel the author gave a time for.
  readonly transportTimes = input.required<TransportTimeDto[]>();
  readonly pending = input(false);

  readonly planRequested = output<ChosenDeparture>();

  // The date starts as today; the month is "1" to "12" as text, because that is what a select holds.
  protected readonly form = form(
    signal({
      day: new Date().getDate() as number | null,
      month: String(new Date().getMonth() + 1),
      year: THIS_YEAR as number | null,
      time: '',
      transport: '' as TransportMode | '',
    }),
    (path) => {
      // The limits also stop the arrows of the number fields, so they cannot leave the calendar.
      const dayCount = ({ valueOf }: FieldContext<number | null>) =>
        new Date(valueOf(path.year) ?? THIS_YEAR, Number(valueOf(path.month)), 0).getDate();
      const message = (day: FieldContext<number | null>) => `Unesite dan od 1 do ${dayCount(day)}.`;
      required(path.day, { message });
      min(path.day, 1, { message });
      max(path.day, dayCount, { message });
      validate(path.day, ({ value }) => wholeNumber(value()));
      required(path.year, { message: 'Unesite godinu.' });
      min(path.year, THIS_YEAR, { message: `Godina je najmanje ${THIS_YEAR}.` });
      max(path.year, LAST_YEAR, { message: `Godina je najviše ${LAST_YEAR}.` });
      validate(path.year, ({ value }) => wholeNumber(value()));
      required(path.time, { message: 'Izaberite vreme.' });
      required(path.transport, { message: 'Izaberite način kretanja.' });
    },
  );

  // Places open by the day of the week, so the chosen date is shown with its day.
  protected readonly weekday = computed(() => {
    if (!this.form.day().valid() || !this.form.year().valid()) {
      return null;
    }
    return WEEKDAY_NAMES[new Date(`${this.date()}T00:00`).getDay()];
  });

  protected readonly monthNames = MONTH_NAMES;
  protected readonly transportLabels = transportLabels;
  protected readonly formatMinutes = formatMinutes;

  ngOnInit(): void {
    this.form.transport().value.set(this.transportTimes()[0]?.transport ?? '');
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const { time, transport } = this.form().value();
    if (!this.form().valid() || transport === '') {
      this.form().markAsTouched();
      return;
    }
    this.planRequested.emit({ departure: `${this.date()}T${time}`, transport });
  }

  // "2027-07-12"
  private date(): string {
    const { day, month, year } = this.form().value();
    return `${year}-${month.padStart(2, '0')}-${String(day).padStart(2, '0')}`;
  }
}

function wholeNumber(value: number | null) {
  return value === null || Number.isInteger(value)
    ? undefined
    : { kind: 'whole', message: 'Unesite ceo broj.' };
}
