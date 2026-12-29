import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatKm, formatMinutes } from '../../../../shared/util/format';
import {
  MissingKeyPointsDto,
  StoryRating,
  TourDifficulty,
  TourDto,
  TransportMode,
} from '../../api/exploration-api-types';
import type { ChosenDeparture } from '../../tour-planning/plan-form/plan-form';
import { PriceBeforeDiscount } from '../price-before-discount/price-before-discount';

const EXCERPT_LENGTH = 150;

export const difficultyLabels: Record<TourDifficulty, string> = {
  Easy: 'Lako',
  Moderate: 'Srednje',
  Hard: 'Teško',
};

export const difficultyBadges: Record<TourDifficulty, string> = {
  Easy: 'badge badge--easy',
  Moderate: 'badge badge--moderate',
  Hard: 'badge badge--hard',
};

export const transportLabels: Record<TransportMode, string> = {
  Walking: 'Peške',
  Bicycle: 'Biciklom',
  Car: 'Automobilom',
};

export const ratingBadges: Record<StoryRating, string> = {
  Complete: 'badge badge--success',
  Shortened: 'badge badge--draft',
  Incomplete: 'badge badge--failed',
};

export const ratingLabels: Record<StoryRating, string> = {
  Complete: '✓ Celovita priča',
  Shortened: '◐ Skraćena priča',
  Incomplete: '⚠ Necelovita priča',
};

// The names of the missing key points, and one label for all that are hidden until the purchase.
export function missingLabels({ names, hiddenCount }: MissingKeyPointsDto): string[] {
  if (hiddenCount === 0) {
    return names;
  }
  const last = hiddenCount % 10;
  const lastTwo = hiddenCount % 100;
  if (last === 1 && lastTwo !== 11) {
    return [...names, `${hiddenCount} sakrivena tačka (naziv se vidi posle kupovine)`];
  }
  const points =
    last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)
      ? 'sakrivene tačke'
      : 'sakrivenih tačaka';
  return [...names, `${hiddenCount} ${points} (nazivi se vide posle kupovine)`];
}

// One tour in the list beside the map: what it is on the left, and on the right what it is to
// this tourist, the tour in progress, a bought tour, their own tour or a price, with the one
// action that fits.
@Component({
  imports: [PriceBeforeDiscount, RouterLink],
  selector: 'app-tour-card',
  styleUrl: './tour-card.scss',
  templateUrl: './tour-card.html',
})
export class TourCard {
  readonly tour = input.required<TourDto>();
  // Null when the tour has no price yet; zero when it is free.
  readonly price = input.required<number | null>();
  readonly regularPrice = input.required<number | null>();
  // Null when the tour has no active discount.
  readonly discountPercent = input.required<number | null>();
  readonly isInProgress = input(false);
  readonly isPurchased = input(false);
  readonly isOwn = input(false);
  // Null when the search has no departure.
  readonly storyRating = input<StoryRating | null>(null);
  // The key points essential for the story that are missing at the searched departure.
  readonly missingKeyPoints = input<MissingKeyPointsDto | null>(null);
  // The searched departure; a buyer opens the plan for it, because only a buyer may see the plan.
  readonly departure = input<ChosenDeparture | null>(null);
  // Highlighted while its pin is under the mouse or chosen on the map.
  readonly active = input(false);
  // False when the tour has no place on the map, so "Na mapi" has nothing to show.
  readonly hasPin = input(false);

  // "⌖ Na mapi": the page flies the map to the tour's pin.
  readonly showOnMap = output<void>();

  protected readonly difficultyLabels = difficultyLabels;
  protected readonly difficultyBadges = difficultyBadges;
  protected readonly ratingLabels = ratingLabels;
  protected readonly ratingBadges = ratingBadges;
  protected readonly missingText = computed(() => {
    const missing = this.missingKeyPoints();
    return missing === null ? '' : missingLabels(missing).join(', ');
  });

  // The first 150 characters of the description, with "…" when it is longer.
  protected readonly excerpt = computed(() => {
    const description = this.tour().description;
    return description.length > EXCERPT_LENGTH
      ? `${description.slice(0, EXCERPT_LENGTH)}…`
      : description;
  });

  protected readonly length = computed(() => formatKm(this.tour().lengthInKm));

  protected readonly times = computed(() =>
    this.tour().transportTimes.map((time) => ({
      transport: time.transport,
      text: `${transportLabels[time.transport]} ${formatMinutes(time.minutes)}`,
    })),
  );
}
