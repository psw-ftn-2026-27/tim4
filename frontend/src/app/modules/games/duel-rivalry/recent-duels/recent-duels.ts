import { Component, input } from '@angular/core';
import { formatDate, formatNumber } from '../../../../shared/util/format';
import { DuelResult, RivalryDuelDto, RivalryRoundDto, RoundWonBy } from '../../api/games-api-types';

export const RESULT_LABELS: Record<DuelResult, string> = {
  Win: 'Pobeda',
  Loss: 'Poraz',
  Draw: 'Nerešeno',
};

// The symbol in a round's cell, so the cell does not speak by its colour alone.
export const WON_BY_SYMBOLS: Record<RoundWonBy, string> = {
  Player: '✓',
  Opponent: '✗',
  Nobody: '–',
};

// The latest duels between two rivals, each as a strip of its rounds in order: one cell per
// round, coloured by who won it (the signed-in explorer, the opponent or nobody), with the
// round winner's answer time. A legend above the strips names the three colours.
@Component({
  selector: 'app-recent-duels',
  templateUrl: './recent-duels.html',
  styleUrl: './recent-duels.scss',
})
export class RecentDuels {
  readonly duels = input.required<RivalryDuelDto[]>();
  readonly opponentName = input.required<string>();

  protected readonly resultLabels = RESULT_LABELS;
  protected readonly symbols = WON_BY_SYMBOLS;
  protected readonly date = formatDate;

  protected seconds(round: RivalryRoundDto): string {
    return round.winnerAnswerSeconds === null ? '—' : formatNumber(round.winnerAnswerSeconds) + ' s';
  }

  // What a screen reader says for one cell, "Runda 2: dobio je protivnik, 4,1 s".
  protected roundLabel(round: RivalryRoundDto, index: number): string {
    const number = `Runda ${index + 1}: `;
    switch (round.wonBy) {
      case 'Player':
        return number + 'dobili ste, ' + this.seconds(round);
      case 'Opponent':
        return number + 'dobio je protivnik, ' + this.seconds(round);
      case 'Nobody':
        return number + 'niko je nije dobio';
    }
  }
}
