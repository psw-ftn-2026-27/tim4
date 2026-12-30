import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RivalryDto } from '../../api/games-api-types';
import { RecentDuels } from '../recent-duels/recent-duels';
import { ScoreColumn } from '../score-column/score-column';

// The score between the signed-in explorer and one opponent: both sides next to each other,
// then the latest duels as strips of rounds. The page only reads.
@Component({
  imports: [RouterLink, RecentDuels, ScoreColumn],
  selector: 'app-rivalry-score',
  templateUrl: './rivalry-score.html',
  styleUrl: './rivalry-score.scss',
})
export class RivalryScore {
  readonly opponentId = input.required<string>();

  protected readonly rivalry = httpResource<RivalryDto>(
    () => `/api/games/rivals/${this.opponentId()}`,
  );

  // The server answers 404 when the two have not finished a duel together.
  protected readonly notFound = computed(() => {
    const error = this.rivalry.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly opponentName = computed(() =>
    this.rivalry.hasValue() ? (this.rivalry.value().opponentEmail ?? 'Protivnik') : 'Protivnik',
  );
}
