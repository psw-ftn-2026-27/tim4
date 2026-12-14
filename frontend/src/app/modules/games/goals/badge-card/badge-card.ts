import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDate, formatNumber } from '../../../../shared/util/format';
import { BadgeDto } from '../../api/games-api-types';

// The medal is drawn from the place, because the badge images do not exist yet; imageUrl stays
// in the DTO for when the platform team adds them.
const MEDALS: Record<number, string> = {
  1: '🥇',
  2: '🥈',
  3: '🥉',
};

// One badge of the explorer: the medal for the place, the badge's name, the place, the award date
// and the hunt it was won in, as a link to that hunt's page with its locked leaderboard.
@Component({
  selector: 'app-badge-card',
  imports: [RouterLink],
  templateUrl: './badge-card.html',
  styleUrl: './badge-card.scss',
})
export class BadgeCard {
  readonly badge = input.required<BadgeDto>();

  protected readonly medals = MEDALS;
  protected readonly date = formatDate;
  protected readonly number = formatNumber;
}
