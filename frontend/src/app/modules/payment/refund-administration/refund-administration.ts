import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RefundClarificationDto, RefundDecisionDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/refunds/administration';

@Injectable({ providedIn: 'root' })
export class RefundAdministration {
  private readonly http = inject(HttpClient);

  async askForClarification(id: string, dto: RefundClarificationDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/messages`, dto));
  }

  async approve(id: string, dto: RefundDecisionDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/approve`, dto));
  }

  async reject(id: string, dto: RefundDecisionDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reject`, dto));
  }
}
