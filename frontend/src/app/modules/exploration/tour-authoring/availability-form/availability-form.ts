import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { AvailabilityDto, DayOfWeek, SeasonDto } from '../../api/exploration-api-types';

export const MONTH_NAMES = [
  'januar',
  'februar',
  'mart',
  'april',
  'maj',
  'jun',
  'jul',
  'avgust',
  'septembar',
  'oktobar',
  'novembar',
  'decembar',
];

const DAY_LABELS: Record<DayOfWeek, string> = {
  Monday: 'Ponedeljak',
  Tuesday: 'Utorak',
  Wednesday: 'Sreda',
  Thursday: 'Četvrtak',
  Friday: 'Petak',
  Saturday: 'Subota',
  Sunday: 'Nedelja',
};

// The opening hours of one day; the times ("09:00") count only while isOpen is on.
export interface DayHoursValue {
  day: DayOfWeek;
  isOpen: boolean;
  start: string;
  end: string;
}

// One part of the year; a month is the number "1" to "12" as text, because that is what a select
// holds.
export interface SeasonValue {
  startDay: number | null;
  startMonth: string;
  endDay: number | null;
  endMonth: string;
}

// The form's model. The seasons count only while hasSeason is on.
export interface AvailabilityFormValue {
  isTemporarilyClosed: boolean;
  hasSeason: boolean;
  seasons: SeasonValue[];
  openingHours: DayHoursValue[];
}

export function toFormValue(availability: AvailabilityDto): AvailabilityFormValue {
  // Switching the season on starts with one whole-year period, which the author then shortens.
  const seasons =
    availability.seasons.length > 0
      ? availability.seasons
      : [{ startMonth: 1, startDay: 1, endMonth: 12, endDay: 31 }];
  return {
    isTemporarilyClosed: availability.isTemporarilyClosed,
    hasSeason: availability.seasons.length > 0,
    seasons: seasons.map((season) => ({
      startDay: season.startDay,
      startMonth: String(season.startMonth),
      endDay: season.endDay,
      endMonth: String(season.endMonth),
    })),
    openingHours: (Object.keys(DAY_LABELS) as DayOfWeek[]).map((day) => {
      const hours = availability.openingHours.find((item) => item.day === day);
      return {
        day,
        isOpen: hours !== undefined,
        start: hours?.start.slice(0, 5) ?? '09:00',
        end: hours?.end.slice(0, 5) ?? '17:00',
      };
    }),
  };
}

export function toAvailabilityDto(value: AvailabilityFormValue): AvailabilityDto {
  return {
    seasons: value.hasSeason ? value.seasons.map(toSeasonDto) : [],
    openingHours: value.openingHours
      .filter((hours) => hours.isOpen)
      .map((hours) => ({
        day: hours.day,
        start: `${hours.start}:00`,
        end: `${hours.end}:00`,
      })),
    isTemporarilyClosed: value.isTemporarilyClosed,
  };
}

function toSeasonDto(value: SeasonValue): SeasonDto {
  return {
    startMonth: Number(value.startMonth),
    startDay: value.startDay ?? 0,
    endMonth: Number(value.endMonth),
    endDay: value.endDay ?? 0,
  };
}

// The same rule as on the server: a season whose start is later than its end runs over New Year.
export function isInSeason(season: SeasonDto, month: number, day: number): boolean {
  const start = season.startMonth * 100 + season.startDay;
  const end = season.endMonth * 100 + season.endDay;
  const date = month * 100 + day;
  return start <= end ? start <= date && date <= end : start <= date || date <= end;
}

// The checks below return the message for one field, or null when the field is right. The page
// uses them to validate the form, and this component to show each message at its own field.

// February has 29 days here, as on the server, so a season may start or end on that day.
export function seasonDayError(day: number | null, month: string): string | null {
  const dayCount = new Date(2000, Number(month), 0).getDate();
  return day !== null && Number.isInteger(day) && day >= 1 && day <= dayCount
    ? null
    : `Unesite dan od 1 do ${dayCount}.`;
}

// Two seasons share a day exactly when one of them includes the first day of the other.
export function seasonOverlapError(season: SeasonValue, seasons: SeasonValue[]): string | null {
  const checked = toSeasonDto(season);
  const overlaps = seasons
    .filter((other) => other !== season)
    .map(toSeasonDto)
    .some(
      (other) =>
        isInSeason(checked, other.startMonth, other.startDay) ||
        isInSeason(other, checked.startMonth, checked.startDay),
    );
  return overlaps ? 'Ovaj period se preklapa sa drugim.' : null;
}

export function hoursStartError(hours: DayHoursValue): string | null {
  return hours.isOpen && hours.start === '' ? 'Unesite početak.' : null;
}

export function hoursEndError(hours: DayHoursValue): string | null {
  if (!hours.isOpen) {
    return null;
  }
  if (hours.end === '') {
    return 'Unesite kraj.';
  }
  return hours.end === hours.start ? 'Početak i kraj ne mogu biti isti.' : null;
}

// The same rule as on the server: hours whose end is earlier than their start run past midnight.
export function isPastMidnight(hours: { start: string; end: string }): boolean {
  return hours.end !== '' && hours.end < hours.start;
}

// The conditions of one key point or alternative. The page owns the form() and sends the command.
@Component({
  imports: [FormField],
  selector: 'app-availability-form',
  styleUrl: './availability-form.scss',
  templateUrl: './availability-form.html',
})
export class AvailabilityForm {
  readonly fields = input.required<FieldTree<AvailabilityFormValue>>();
  readonly title = input.required<string>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly save = output<void>();
  readonly cancelled = output<void>();

  protected readonly monthNames = MONTH_NAMES;
  protected readonly dayLabels = DAY_LABELS;
  protected readonly seasonOverlapError = seasonOverlapError;
  protected readonly hoursStartError = hoursStartError;
  protected readonly hoursEndError = hoursEndError;
  protected readonly isPastMidnight = isPastMidnight;

  // What to show under a day of a season. The field's own errors mean that the browser could not
  // read the entered value, such as "1e"; the model then still holds the last number.
  protected shownDayError(field: FieldTree<number | null>, month: string): string | null {
    return field().errors().length > 0 ? 'Unesite broj.' : seasonDayError(field().value(), month);
  }

  // What to show under a time: an empty field complains only once the author has left
  // it. The field's own errors mean that the browser could not read a half-entered value.
  protected shownError(field: FieldTree<string>, error: string | null): string | null {
    if (field().touched() && field().errors().length > 0) {
      return 'Unesite celu vrednost.';
    }
    return field().touched() || field().value() !== '' ? error : null;
  }

  // A day that was just switched on starts with the hours of the nearest open day above it, because
  // most places keep the same hours on several days.
  protected copyHoursFromAbove(dayIndex: number): void {
    const days = this.fields().openingHours().value();
    const above = days
      .slice(0, dayIndex)
      .filter((hours) => hours.isOpen)
      .at(-1);
    if (days[dayIndex].isOpen && above !== undefined) {
      const { start, end } = above;
      this.fields()
        .openingHours()
        .value.update((all) =>
          all.map((hours, index) => (index === dayIndex ? { ...hours, start, end } : hours)),
        );
    }
  }

  // The new period is the month after the last one, which the author then changes.
  protected addSeason(): void {
    this.fields()
      .seasons()
      .value.update((seasons) => {
        const month = (Number(seasons[seasons.length - 1].endMonth) % 12) + 1;
        const lastDay = new Date(2000, month, 0).getDate();
        const added = {
          startDay: 1,
          startMonth: String(month),
          endDay: lastDay,
          endMonth: String(month),
        };
        return [...seasons, added];
      });
  }

  protected removeSeason(seasonIndex: number): void {
    this.fields()
      .seasons()
      .value.update((seasons) => seasons.filter((_, index) => index !== seasonIndex));
  }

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
