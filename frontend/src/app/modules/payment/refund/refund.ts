import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RequestRefundDto, SendRefundMessageDto } from '../api/payment-api-types';

@Injectable({ providedIn: 'root' })
export class Refund {
  private readonly http = inject(HttpClient);

  requestRefund(dto: RequestRefundDto): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/payment/refunds', dto));
  }

  async sendRefundMessage(id: string, dto: SendRefundMessageDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/payment/refunds/${id}/messages`, dto));
  }
}
