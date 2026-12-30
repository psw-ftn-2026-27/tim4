import { Component, input } from '@angular/core';
import { formatNumber } from '../../../../shared/util/format';
import { RivalryScoreDto } from '../../api/games-api-types';

// One player's side of the score between two rivals. The page shows it twice, the signed-in
// explorer and the opponent, so the two sides line up row by row.
@Component({
  selector: 'app-score-column',
  templateUrl: './score-column.html',
  styleUrl: './score-column.scss',
})
export class ScoreColumn {
  readonly title = input.required<string>();
  readonly score = input.required<RivalryScoreDto>();

  protected readonly number = formatNumber;
}
