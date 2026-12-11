import { Component, input, output } from '@angular/core';

// One row of the leaderboard, already written for the user by the page.
export interface LeaderboardRow {
  rank: number;
  name: string;
  durationText: string;
  completedAtText: string;
  isOwn: boolean;
}

@Component({
  selector: 'app-hunt-leaderboard',
  templateUrl: './hunt-leaderboard.html',
  styleUrl: './hunt-leaderboard.scss',
})
export class HuntLeaderboard {
  readonly rows = input.required<LeaderboardRow[]>();
  readonly page = input.required<number>();
  readonly pageCount = input.required<number>();
  readonly pageChange = output<number>();
}
