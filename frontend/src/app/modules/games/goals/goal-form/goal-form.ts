import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { GoalType } from '../../api/games-api-types';

export const GOAL_LABELS: Record<GoalType, string> = {
  Experience: 'Sakupljanje XP-a',
  SocialChallenges: 'Društveni izazovi',
  Quizzes: 'Kvizovi',
  LocationChallenges: 'Lokacijski izazovi',
  TreasureHunts: 'Potrage za blagom',
};

export interface GoalFormValue {
  type: GoalType;
  target: number | null;
  deadline: string;
}

@Component({
  selector: 'app-goal-form',
  imports: [FormField],
  templateUrl: './goal-form.html',
})
export class GoalForm {
  readonly fields = input.required<FieldTree<GoalFormValue>>();
  readonly editing = input(false);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly save = output<void>();
  readonly cancelled = output<void>();

  protected readonly types = Object.entries(GOAL_LABELS);

  protected submit(event: Event): void {
    event.preventDefault();
    const form = this.fields()();
    if (form.invalid()) {
      form.markAsTouched();
      return;
    }
    this.save.emit();
  }
}
