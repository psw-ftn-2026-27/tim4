import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetDistrictNicknameDto } from '../api/district-api-types';

@Injectable({ providedIn: 'root' })
export class DistrictBrowsing {
  private readonly http = inject(HttpClient);

  setNickname(content: SetDistrictNicknameDto): Promise<void> {
    return firstValueFrom(this.http.put<void>('/api/games/districts/me/nickname', content));
  }
}
