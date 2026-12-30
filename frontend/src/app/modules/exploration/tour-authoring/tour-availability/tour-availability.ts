import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { AuthoredTourDto, KeyPointAvailabilityDto } from '../../api/exploration-api-types';
import {
  AvailabilityForm,
  AvailabilityFormValue,
  MONTH_NAMES,
  hoursEndError,
  hoursStartError,
  seasonDayError,
  seasonOverlapError,
  toAvailabilityDto,
  toFormValue,
} from '../availability-form/availability-form';
import { AvailabilityRow, TimelineMonth, TimelineRow } from '../availability-row/availability-row';
import { EditorSteps } from '../editor-steps/editor-steps';
import { TourAuthoring } from '../tour-authoring';

const NO_CONDITIONS = toFormValue({ seasons: [], openingHours: [], isTemporarilyClosed: false });

// The optional step of the tour editor: when each key point and each alternative is available,
// over the next 12 months. The conditions can change in every state of the tour.
@Component({
  imports: [AvailabilityForm, AvailabilityRow, EditorSteps, RouterLink],
  selector: 'app-tour-availability',
  styleUrl: './tour-availability.scss',
  templateUrl: './tour-availability.html',
})
export class TourAvailability {
  private readonly tourAuthoring = inject(TourAuthoring);

  // The tour ID from the route mine/:id/availability.
  readonly id = input.required<string>();

  protected readonly tours = httpResource<AuthoredTourDto[]>(() => '/api/exploration/tours/mine');
  protected readonly keyPoints = httpResource<KeyPointAvailabilityDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/availability`,
  );
  protected readonly tour = computed(
    () => (this.tours.value() ?? []).find((item) => item.tour.id === this.id())?.tour ?? null,
  );

  protected readonly months = twelveMonthsFrom(new Date());
  // The first shown month is the current one, so today is this many days after the start.
  protected readonly todayPosition = positionOfDay(new Date().getDate(), this.months);
  // "decembar 2026. – novembar 2027."
  protected readonly shownPeriod = [this.months[0], this.months[11]]
    .map(({ month, year }) => `${MONTH_NAMES[month - 1]} ${year}.`)
    .join(' – ');

  // Each key point, followed by its alternatives in order of priority.
  protected readonly rows = computed(() =>
    (this.keyPoints.value() ?? []).flatMap((keyPoint, index): TimelineRow[] => [
      {
        id: keyPoint.id,
        keyPointId: keyPoint.id,
        alternativeId: null,
        title: `${index + 1}. ${keyPoint.name}`,
        isSecondary: keyPoint.isSecondary,
        availability: keyPoint.availability,
        reportCount: keyPoint.reportCount,
        lastReportedAt: keyPoint.lastReportedAt,
      },
      ...keyPoint.alternatives.map((alternative, alternativeIndex) => ({
        id: alternative.id,
        keyPointId: keyPoint.id,
        alternativeId: alternative.id,
        title: `Alternativa ${alternativeIndex + 1}: ${alternative.name}`,
        isSecondary: keyPoint.isSecondary,
        availability: alternative.availability,
        reportCount: alternative.reportCount,
        lastReportedAt: alternative.lastReportedAt,
      })),
    ]),
  );

  // The row whose form is open under it.
  protected readonly editedRow = signal<TimelineRow | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  // A rejected "Zatvori do daljnjeg", shown next to the button of its row.
  protected readonly closeError = signal<{ rowId: string; message: string } | null>(null);

  protected readonly form = form(signal<AvailabilityFormValue>(NO_CONDITIONS), (path) => {
    // The two lists carry only the first error; the form shows each one at its own field.
    validate(path.seasons, ({ value, valueOf }) =>
      valueOf(path.hasSeason)
        ? toFormError(
            firstError(
              value().flatMap((season) => [
                seasonDayError(season.startDay, season.startMonth),
                seasonDayError(season.endDay, season.endMonth),
                seasonOverlapError(season, value()),
              ]),
            ),
          )
        : undefined,
    );
    validate(path.openingHours, ({ value }) =>
      toFormError(
        firstError(value().flatMap((hours) => [hoursStartError(hours), hoursEndError(hours)])),
      ),
    );
  });

  protected startEdit(row: TimelineRow): void {
    this.error.set(null);
    this.closeError.set(null);
    this.notice.set(null);
    this.form().reset(toFormValue(row.availability));
    this.editedRow.set(row);
  }

  protected closeForm(): void {
    this.error.set(null);
    this.editedRow.set(null);
  }

  // The author answers tourists' reports: the place is closed for everyone until the author opens
  // it again in the form.
  protected async closeTemporarily(row: TimelineRow): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.closeError.set(null);
    this.notice.set(null);
    try {
      await this.tourAuthoring.closeTemporarily(this.id(), row.id);
      this.notice.set(`Mesto „${row.title}“ je zatvoreno do daljnjeg.`);
      this.keyPoints.reload();
    } catch (failure) {
      this.closeError.set({
        rowId: row.id,
        message: serverMessage(failure, 'Mesto nije zatvoreno. Pokušajte ponovo.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  // An essential key point becomes secondary, and a secondary one essential.
  protected async changeMark(row: TimelineRow): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.closeError.set(null);
    this.notice.set(null);
    try {
      if (row.isSecondary) {
        await this.tourAuthoring.markAsEssential(this.id(), row.keyPointId);
        this.notice.set(`Tačka „${row.title}“ je označena kao ključna.`);
      } else {
        await this.tourAuthoring.markAsSecondary(this.id(), row.keyPointId);
        this.notice.set(`Tačka „${row.title}“ je označena kao sporedna.`);
      }
      this.keyPoints.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Oznaku tačke nije moguće promeniti.'));
    } finally {
      this.pending.set(false);
    }
  }

  // The form calls it only when it is valid.
  protected async save(): Promise<void> {
    const row = this.editedRow();
    if (row === null) {
      return;
    }
    const dto = toAvailabilityDto(this.form().value());
    this.pending.set(true);
    this.error.set(null);
    try {
      if (row.alternativeId === null) {
        await this.tourAuthoring.changeAvailability(this.id(), row.keyPointId, dto);
      } else {
        await this.tourAuthoring.changeAlternativeAvailability(
          this.id(),
          row.keyPointId,
          row.alternativeId,
          dto,
        );
      }
      this.notice.set('Uslovi su sačuvani.');
      this.keyPoints.reload();
      this.closeForm();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Uslovi nisu sačuvani. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}

// The month of the given day and the eleven after it.
function twelveMonthsFrom(today: Date): TimelineMonth[] {
  return Array.from({ length: 12 }, (_, index) => {
    const first = new Date(today.getFullYear(), today.getMonth() + index, 1);
    const year = first.getFullYear();
    const month = first.getMonth() + 1;
    // Day 0 of the next month is the last day of this one.
    return { year, month, dayCount: new Date(year, month, 0).getDate() };
  });
}

// The middle of a day of the first month, as a percentage of the width of the timeline.
function positionOfDay(day: number, months: TimelineMonth[]): number {
  const dayCount = months.reduce((sum, month) => sum + month.dayCount, 0);
  return ((day - 0.5) / dayCount) * 100;
}

function firstError(errors: (string | null)[]): string | null {
  return errors.find((error) => error !== null) ?? null;
}

function toFormError(message: string | null) {
  return message === null ? undefined : { kind: 'availability', message };
}
