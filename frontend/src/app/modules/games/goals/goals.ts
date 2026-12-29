import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Auth } from '../../../core/auth/auth';
import { CreateGoalDto, UpdateGoalDto } from '../api/games-api-types';

const BASE_URL = '/api/games/goals';

@Injectable({ providedIn: 'root' })
export class Goals {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(Auth);
  private readonly xpReturn = signal<{ userId: string; page: number } | null>(null);

  rememberXpPage(page: number): void {
    const user = this.auth.user();
    if (user) this.xpReturn.set({ userId: user.id, page });
  }

  takeXpPage(): number | null {
    const previous = this.xpReturn();
    this.xpReturn.set(null);
    return previous && previous.userId === this.auth.user()?.id ? previous.page : null;
  }

  async create(dto: CreateGoalDto): Promise<void> {
    await firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async update(id: string, dto: UpdateGoalDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(BASE_URL + '/' + id, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(BASE_URL + '/' + id));
  }
}
