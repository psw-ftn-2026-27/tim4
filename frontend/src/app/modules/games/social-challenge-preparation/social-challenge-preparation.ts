import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SocialChallengeDetailsDto } from '../api/games-api-types';

const baseUrl = '/api/games/social-challenges';

@Injectable({ providedIn: 'root' })
export class SocialChallengePreparation {
  private readonly http = inject(HttpClient);
  private readonly saveNotice = signal<string | null>(null);

  takeSaveNotice(): string | null {
    const message = this.saveNotice();
    this.saveNotice.set(null);
    return message;
  }

  async create(details: SocialChallengeDetailsDto): Promise<string> {
    const id = await firstValueFrom(this.http.post<string>(baseUrl, details));
    this.saveNotice.set('Društveni izazov je kreiran.');
    return id;
  }

  async update(id: string, details: SocialChallengeDetailsDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${baseUrl}/${id}`, details));
    this.saveNotice.set('Društveni izazov je izmenjen.');
  }

  async remove(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${baseUrl}/${id}`));
  }
  async publish(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${baseUrl}/${id}/publish`, {}));
  }

  async retire(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${baseUrl}/${id}/retire`, {}));
  }

  async returnToDraft(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${baseUrl}/${id}/return-to-draft`, {}));
  }

  async unarchive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${baseUrl}/${id}/unarchive`, {}));
  }

  async archive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${baseUrl}/${id}/archive`, {}));
  }
}
