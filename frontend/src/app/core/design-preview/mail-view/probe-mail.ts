import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SendProbeMailDto } from './probe-mail-dto';

// The one command of the probe mail page: ask for a team-gathering notice.
@Injectable({ providedIn: 'root' })
export class ProbeMail {
  private readonly http = inject(HttpClient);

  async send(dto: SendProbeMailDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/mail/preview', dto));
  }
}
