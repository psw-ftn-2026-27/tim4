import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AnswerDuelDto } from '../api/games-api-types';

const BASE_URL = '/api/games/duels';

// The commands of the duel page. Opening and joining a duel run on the challenge map, so they
// live in QuizSolving.
@Injectable({ providedIn: 'root' })
export class DuelPlaying {
  private readonly http = inject(HttpClient);

  async cancel(duelId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${duelId}/cancel`, {}));
  }

  async answer(duelId: string, dto: AnswerDuelDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${duelId}/answer`, dto));
  }

  async surrender(duelId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${duelId}/surrender`, {}));
  }
}
