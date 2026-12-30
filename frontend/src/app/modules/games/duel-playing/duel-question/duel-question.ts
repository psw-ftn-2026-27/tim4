import { Component, input, output } from '@angular/core';

// The question of a round with its options. A click on an option raises optionToggle with its
// index; the page keeps the selection. Once locked, the options cannot be clicked. After the
// round, correctOptions marks the correct ones; while the round runs it is null.
@Component({
  selector: 'app-duel-question',
  templateUrl: './duel-question.html',
  styleUrl: './duel-question.scss',
})
export class DuelQuestion {
  readonly question = input.required<string>();
  readonly options = input.required<string[]>();
  readonly selected = input.required<number[]>();
  readonly locked = input.required<boolean>();
  readonly correctOptions = input.required<number[] | null>();
  readonly optionToggle = output<number>();
}
