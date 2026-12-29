import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { DistrictContentDto } from '../api/district-api-types';

@Injectable({ providedIn: 'root' })
export class DistrictAuthoring {
  private readonly http = inject(HttpClient);

  create(content: DistrictContentDto): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/games/districts', content));
  }
}
