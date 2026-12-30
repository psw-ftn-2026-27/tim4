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
import { TransportMode } from '../../api/exploration-api-types';
import { MONTH_NAMES } from '../../tour-authoring/availability-form/availability-form';
import { transportLabels } from '../../tour-browsing/tour-card/tour-card';

// What the tourist chose. The departure is a local clock time, such as "2027-01-02T17:00".
export interface ChosenDeparture {
  departure: string;
  transport: TransportMode;
}

// A way of travel to choose from. The minutes are null in the search, where every tour has its own.
export interface TransportOption {
  transport: TransportMode;
  minutes: number | null;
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

// The date, the time and the way of travel to plan or search for. The date is entered as
// day, month and year, because the browser's own date field orders them by its language. Only the
// year is kept out of the past here; the server rejects any departure that has already passed.
@Component({
  imports: [FormField],
  selector: 'app-plan-form',
  styleUrl: './plan-form.scss',
  templateUrl: './plan-form.html',
})
export class PlanForm implements OnInit {
  // On the plan page only the ways of travel the author gave a time for.
  readonly transportTimes = input.required<TransportOption[]>();
  readonly submitLabel = input('Prikaži plan');
  // The departure the form starts with; without one it starts as today.
  readonly initial = input<ChosenDeparture | null>(null);
  // True when the tourist sets out right away and chooses only the way of travel.
  readonly leavingNow = input(false);
  readonly pending = input(false);
  // Why the server rejected the departure, shown above the button.
  readonly error = input<string | null>(null);

  readonly planRequested = output<ChosenDeparture>();

  // The month is "1" to "12" as text, because that is what a select holds.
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
      required(path.time, { message: 'Izaberite vreme.', when: () => !this.leavingNow() });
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
    const initial = this.initial();
    if (initial === null) {
      this.form.transport().value.set(this.transportTimes()[0]?.transport ?? '');
      return;
    }
    const [date, time] = initial.departure.split('T');
    const [year, month, day] = date.split('-').map(Number);
    this.form().value.set({ day, month: String(month), year, time, transport: initial.transport });
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const { time, transport } = this.form().value();
    if (!this.form().valid() || transport === '') {
      this.form().markAsTouched();
      return;
    }
    const departure = this.leavingNow() ? localNow() : `${this.date()}T${time}`;
    this.planRequested.emit({ departure, transport });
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

// The departure an address carries: ?departure=2027-01-02T17:00&transport=Walking. Null when it has
// none, or one that was changed by hand into something else.
export function departureFromAddress(
  departure: string | undefined,
  transport: string | undefined,
): ChosenDeparture | null {
  const isDeparture =
    /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(departure ?? '') &&
    !Number.isNaN(new Date(departure!).getTime());
  return isDeparture && Object.hasOwn(transportLabels, transport ?? '')
    ? { departure: departure!, transport: transport as TransportMode }
    : null;
}

// The local clock time right now, in whole minutes, such as "2027-01-02T17:00".
export function localNow(): string {
  const now = new Date();
  const pad = (value: number) => String(value).padStart(2, '0');
  const date = `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
  return `${date}T${pad(now.getHours())}:${pad(now.getMinutes())}`;
}

// "2027-01-02T17:00" becomes "2027-01-02T17:00:00+01:00", with the browser's offset on that date,
// which differs between summer and winter.
export function withOffset(departure: string): string {
  // getTimezoneOffset counts minutes from local time to UTC, so east of Greenwich is negative.
  const offset = -new Date(departure).getTimezoneOffset();
  const pad = (value: number) => String(value).padStart(2, '0');
  const hours = pad(Math.floor(Math.abs(offset) / 60));
  const minutes = pad(Math.abs(offset) % 60);
  return `${departure}:00${offset < 0 ? '-' : '+'}${hours}:${minutes}`;
}
