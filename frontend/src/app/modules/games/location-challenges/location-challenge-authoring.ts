import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { serverMessage } from '../../../shared/util/server-message';
import { LocationChallengeContentDto } from '../api/games-api-types';

export function challengeMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 401) return 'Prijavite se ponovo.';
    if (error.status === 403) return 'Nemate dozvolu za ovu radnju.';
    if (error.status === 413) return 'Zahtev je prevelik. Smanjite veličinu datoteka.';
    if (error.status >= 500) return fallback;
  }
  const message = serverMessage(error, fallback).trim();
  switch (message) {
    case 'One or more validation errors occurred.':
      return 'Proverite unete podatke i pokušajte ponovo.';
    case 'The data was changed by another request. Reload and try again.':
      return 'Podaci su u međuvremenu izmenjeni. Osvežite stranicu i pokušajte ponovo.';
    case 'An image cannot be empty.':
      return 'Slika ne sme biti prazna.';
    case 'An image cannot be larger than 5 MB.':
      return 'Slika ne sme biti veća od 5 MB.';
    case 'An image must be a JPEG or PNG file.':
      return 'Slika mora biti u formatu JPEG ili PNG.';
    case '':
    case 'Bad Request':
    case 'Not Found':
    case 'Conflict':
    case 'An unexpected error occurred.':
      return fallback;
    default:
      return message;
  }
}

@Injectable({ providedIn: 'root' })
export class LocationChallengeAuthoring {
  private readonly http = inject(HttpClient);
  private readonly createdId = signal<string | null>(null);
  readonly returnPage = signal(1);

  takeCreatedId(): string | null {
    const id = this.createdId();
    this.createdId.set(null);
    return id;
  }

  takeReturnPage(): number {
    const page = this.returnPage();
    this.returnPage.set(1);
    return page;
  }

  changeState(id: string, action: 'publish' | 'retire' | 'archive' | 'return-to-draft' | 'unarchive'): Promise<void> {
    return firstValueFrom(this.http.post<void>(`/api/games/location-challenges/${id}/${action}`, null));
  }

  remove(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`/api/games/location-challenges/${id}`));
  }

  async create(content: LocationChallengeContentDto): Promise<string> {
    const request = new FormData();
    request.append('name', content.name);
    request.append('startLatitude', String(content.startLatitude));
    request.append('startLongitude', String(content.startLongitude));
    request.append('xpReward', String(content.xpReward));
    content.points.forEach((point, index) => {
      request.append(`points[${index}].latitude`, String(point.latitude));
      request.append(`points[${index}].longitude`, String(point.longitude));
      request.append(`points[${index}].image`, point.image);
    });
    const id = await firstValueFrom(this.http.post<string>('/api/games/location-challenges', request));
    this.createdId.set(id);
    return id;
  }
}
