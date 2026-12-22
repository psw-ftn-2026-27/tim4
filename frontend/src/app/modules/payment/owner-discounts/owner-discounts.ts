import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChangeDiscountDto, CreateDiscountDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/discounts';

@Injectable({ providedIn: 'root' })
export class OwnerDiscounts {
  private readonly http = inject(HttpClient);

  async createDiscount(dto: CreateDiscountDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async changeDiscount(id: string, dto: ChangeDiscountDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async deleteDiscount(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }

  async endDiscountEarly(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/end`, null));
  }
}
