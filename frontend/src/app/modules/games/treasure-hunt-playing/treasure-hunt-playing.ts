import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BarRefresh } from '../../../shared/bar/bar-refresh';
import { HuntPositionDto, HuntQuestionAnswerDto } from '../api/games-api-types';

const BASE_URL = '/api/games/treasure-hunts';

// The explorer's commands on a treasure hunt: the cart, the start, the quiz, the hidden places and
// abandoning.
@Injectable({ providedIn: 'root' })
export class TreasureHuntPlaying {
  private readonly http = inject(HttpClient);
  private readonly bar = inject(BarRefresh);

  async addToCart(huntId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${huntId}/cart`, null));
    this.bar.refresh();
  }

  async start(huntId: string, position: HuntPositionDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${huntId}/attempt`, position));
  }

  async abandon(huntId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${huntId}/attempt/abandon`, null));
  }

  async answer(huntId: string, questionId: string, answer: HuntQuestionAnswerDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${BASE_URL}/${huntId}/attempt/questions/${questionId}/answer`,
        answer,
      ),
    );
  }

  async check(huntId: string, pointId: string, position: HuntPositionDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${huntId}/attempt/points/${pointId}/check`, position),
    );
  }
}
