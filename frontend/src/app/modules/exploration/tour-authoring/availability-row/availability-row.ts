import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDateTime } from '../../../../shared/util/format';
import {
  AvailabilityDto,
  DayOfWeek,
  OpeningHoursDto,
  SeasonDto,
} from '../../api/exploration-api-types';
import { MONTH_NAMES, isInSeason, isPastMidnight } from '../availability-form/availability-form';

// One month of the timeline, such as December 2026: month is 1 to 12.
export interface TimelineMonth {
  year: number;
  month: number;
  dayCount: number;
}

// One row of the timeline: a key point, or one of its alternatives (then alternativeId is set).
export interface TimelineRow {
  id: string;
  keyPointId: string;
  alternativeId: string | null;
  title: string;
  isSecondary: boolean;
  availability: AvailabilityDto;
  // How many times tourists recently reported the place as closed, and when they last did.
  reportCount: number;
  lastReportedAt: string | null;
}

// Days in a row in the same season, or all out of season (then season is null), drawn as one part
// of the bar.
interface Segment {
  season: SeasonDto | null;
  dayCount: number;
}

// Neighbouring days of the week with the same hours, drawn as one bar from 0 to 24. The closed
// parts and their borders are percentages of the day.
interface DayBar {
  days: string;
  hours: string;
  closedParts: { start: number; end: number }[];
}

const DAYS: { day: DayOfWeek; label: string }[] = [
  { day: 'Monday', label: 'pon' },
  { day: 'Tuesday', label: 'uto' },
  { day: 'Wednesday', label: 'sre' },
  { day: 'Thursday', label: 'čet' },
  { day: 'Friday', label: 'pet' },
  { day: 'Saturday', label: 'sub' },
  { day: 'Sunday', label: 'ned' },
];

export function markLabel(isSecondary: boolean): string {
  return isSecondary ? '☆ Sporedna za priču' : '★ Ključna za priču';
}

// One place on the timeline: its name and conditions as text, and a bar over the shown months.
// Below it, one bar from 0 to 24 for every different set of opening hours in the week.
@Component({
  imports: [RouterLink],
  selector: 'app-availability-row',
  styleUrl: './availability-row.scss',
  templateUrl: './availability-row.html',
})
export class AvailabilityRow {
  readonly tourId = input.required<string>();
  readonly row = input.required<TimelineRow>();
  readonly months = input.required<TimelineMonth[]>();
  // Where today is on the bar, as a percentage of its width.
  readonly todayPosition = input.required<number>();
  readonly disabled = input(false);
  // Only a key point of a draft has a mark that can change; an alternative has no mark.
  readonly canChangeMark = input(false);

  // Why the place could not be closed, shown under its button.
  readonly closeError = input<string | null>(null);

  readonly edit = output<void>();
  readonly changeMark = output<void>();
  readonly closeTemporarily = output<void>();

  // "2 prijave da je zatvoreno, poslednja 30.12.2026. 14:05"; null without reports.
  protected readonly reportsText = computed(() => {
    const { reportCount, lastReportedAt } = this.row();
    if (reportCount === 0 || lastReportedAt === null) {
      return null;
    }
    const last = reportCount % 10;
    const lastTwo = reportCount % 100;
    const reports =
      last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? 'prijave' : 'prijava';
    return `${reportCount} ${reports} da je zatvoreno, poslednja ${formatDateTime(lastReportedAt)}`;
  });

  protected readonly markLabel = markLabel;
  protected readonly monthNames = MONTH_NAMES;
  protected readonly dayParts = [
    { hour: 7, label: '🌅 jutro' },
    { hour: 12, label: '☀️ podne' },
    { hour: 20, label: '🌙 veče' },
  ];
  protected readonly hourMarks = [0, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24];

  protected readonly segments = computed(() => {
    const seasons = this.row().availability.seasons;
    const segments: Segment[] = [];
    for (const { month, dayCount } of this.months()) {
      for (let day = 1; day <= dayCount; day++) {
        const season = seasons.find((item) => isInSeason(item, month, day)) ?? null;
        const last = segments.at(-1);
        if (last?.season === season) {
          last.dayCount++;
        } else {
          segments.push({ season, dayCount: 1 });
        }
      }
    }
    return segments;
  });

  // Seasons that together cover every shown day are the same as no season.
  protected readonly isAllYear = computed(
    () =>
      this.row().availability.seasons.length === 0 ||
      this.segments().every((segment) => segment.season !== null),
  );

  protected readonly seasonText = computed(() =>
    this.isAllYear()
      ? 'Dostupna cele godine'
      : this.row().availability.seasons.map(formatSeason).join(', '),
  );

  // The text on one part of the bar; a part too short for it stays empty, because the heading
  // above names every season.
  protected segmentLabel({ season, dayCount }: Segment): string {
    if (season === null) {
      return dayCount >= 50 ? 'Van sezone' : '';
    }
    if (dayCount >= 90) {
      return formatSeason(season);
    }
    return dayCount >= 45 ? formatShortSeason(season) : '';
  }

  protected readonly dayBars = computed(() => {
    const openingHours = this.row().availability.openingHours;
    if (openingHours.length === 0) {
      return [{ days: 'svaki dan', hours: '0–24 h', closedParts: [] }];
    }
    const hoursOf = (day: DayOfWeek) => openingHours.find((item) => item.day === day) ?? null;
    const groups: { first: string; last: string; key: string; bar: Omit<DayBar, 'days'> }[] = [];
    DAYS.forEach(({ day, label }, index) => {
      // The day before Monday is Sunday.
      const previous = hoursOf(DAYS[(index + 6) % 7].day);
      const bar = toDayBar(hoursOf(day), previous);
      const key = JSON.stringify(bar);
      const group = groups.at(-1);
      if (group?.key === key) {
        group.last = label;
      } else {
        groups.push({ first: label, last: label, key, bar });
      }
    });
    return groups.map(({ first, last, bar }): DayBar => ({
      days: first === last ? first : `${first}–${last}`,
      ...bar,
    }));
  });

  protected readonly worksPastMidnight = computed(() =>
    this.row().availability.openingHours.some(
      (hours) => isPastMidnight(hours) && partOfDay(hours.end) > 0,
    ),
  );
}

// The bar of one day also shows the night that started on the previous day.
function toDayBar(
  hours: OpeningHoursDto | null,
  previous: OpeningHoursDto | null,
): Omit<DayBar, 'days'> {
  const nightEnd = previous !== null && isPastMidnight(previous) ? partOfDay(previous.end) : 0;
  const start = hours === null ? 100 : partOfDay(hours.start);
  const ownEnd = hours === null || isPastMidnight(hours) ? 100 : partOfDay(hours.end);
  const closedParts = [
    { start: nightEnd, end: start },
    { start: Math.max(ownEnd, nightEnd), end: 100 },
  ].filter((part) => part.start < part.end);

  // The text names only the hours that start on this day; the bar shows the rest of the night.
  const text = hours === null ? 'zatvoreno' : `${hours.start.slice(0, 5)}–${hours.end.slice(0, 5)}`;
  return { hours: text, closedParts };
}

// "06:00:00" is 25, a quarter of the day.
function partOfDay(time: string): number {
  const [hour, minute] = time.split(':').map(Number);
  return ((hour * 60 + minute) / (24 * 60)) * 100;
}

// "1. april – 31. oktobar"
function formatSeason(season: SeasonDto): string {
  const start = `${season.startDay}. ${MONTH_NAMES[season.startMonth - 1]}`;
  const end = `${season.endDay}. ${MONTH_NAMES[season.endMonth - 1]}`;
  return `${start} – ${end}`;
}

// "1.12. – 31.1."
function formatShortSeason(season: SeasonDto): string {
  return `${season.startDay}.${season.startMonth}. – ${season.endDay}.${season.endMonth}.`;
}
