import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChangeTargetPriceDto, SetPriceAlertDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/price-alerts';

@Injectable({ providedIn: 'root' })
export class PriceAlerts {
  private readonly http = inject(HttpClient);

  async setAlert(dto: SetPriceAlertDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async changeTargetPrice(id: string, dto: ChangeTargetPriceDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async removeAlert(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
