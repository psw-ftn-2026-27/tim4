import { Component, input } from '@angular/core';

// The top of the duel: the score with the player's own first, the round in progress and the
// seconds left to answer. secondsLeft is null when no round is accepting answers.
@Component({
  selector: 'app-duel-scoreboard',
  templateUrl: './duel-scoreboard.html',
  styleUrl: './duel-scoreboard.scss',
})
export class DuelScoreboard {
  readonly playerScore = input.required<number>();
  readonly otherScore = input.required<number>();
  readonly otherName = input.required<string>();
  readonly roundNumber = input.required<number>();
  readonly roundCount = input.required<number>();
  readonly secondsLeft = input.required<number | null>();
}
