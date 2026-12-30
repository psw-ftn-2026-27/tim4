import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Analytics } from '../../../shared/analytics/analytics';
import {
  AddNarrationTakeDto,
  AttachChallengeDto,
  AvailabilityDto,
  CreateTourDto,
  GenerateNarrationTakeDto,
  KeyPointDetailsDto,
  MoveAlternativeDto,
  PublishTourDto,
  SaveAlternativeDto,
  SaveKeyPointDetailDto,
  TourDto,
  TransportTimeDto,
  TrimNarrationTakeDto,
} from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class TourAuthoring {
  private readonly http = inject(HttpClient);
  private readonly analytics = inject(Analytics);

  async create(dto: CreateTourDto): Promise<TourDto> {
    const tour = await firstValueFrom(this.http.post<TourDto>(BASE_URL, dto));
    this.analytics.track('tour_created', {});
    return tour;
  }

  async publish(id: string, dto: PublishTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, dto));
    this.analytics.track('tour_published', {});
  }

  async archive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/archive`, {}));
  }

  async reactivate(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reactivate`, {}));
  }

  async addTransportTime(id: string, dto: TransportTimeDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/transport-times`, dto));
  }

  async addKeyPoint(tourId: string, dto: KeyPointDetailsDto, image: File): Promise<void> {
    const body = keyPointForm(dto, image);
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${tourId}/key-points`, body));
  }

  // Without a new image the key point keeps the image it already has.
  async updateKeyPoint(
    tourId: string,
    keyPointId: string,
    dto: KeyPointDetailsDto,
    image: File | null,
  ): Promise<void> {
    const body = keyPointForm(dto, image);
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}`, body),
    );
  }

  async removeKeyPoint(tourId: string, keyPointId: string, tourLengthInKm: number): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}`, {
        params: { tourLengthInKm },
      }),
    );
  }

  async addKeyPointDetail(
    tourId: string,
    keyPointId: string,
    dto: SaveKeyPointDetailDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/details`, dto),
    );
  }

  async changeKeyPointDetail(
    tourId: string,
    keyPointId: string,
    detailId: string,
    dto: SaveKeyPointDetailDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/details/${detailId}`,
        dto,
      ),
    );
  }

  // Binds the challenge to the key point, or replaces the one already bound.
  async attachChallenge(tourId: string, keyPointId: string, dto: AttachChallengeDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/challenge`, dto),
    );
  }

  async detachChallenge(tourId: string, keyPointId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/challenge`),
    );
  }

  async removeKeyPointDetail(tourId: string, keyPointId: string, detailId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/details/${detailId}`),
    );
  }

  // Replaces all the conditions of the key point with the given ones.
  async changeAvailability(
    tourId: string,
    keyPointId: string,
    dto: AvailabilityDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/availability`, dto),
    );
  }

  async changeAlternativeAvailability(
    tourId: string,
    keyPointId: string,
    alternativeId: string,
    dto: AvailabilityDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/alternatives/${alternativeId}/availability`,
        dto,
      ),
    );
  }

  // The place is a key point or an alternative. Its season and opening hours stay as they are.
  async closeTemporarily(tourId: string, placeId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${tourId}/places/${placeId}/close-temporarily`, {}),
    );
  }

  async markAsSecondary(tourId: string, keyPointId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/mark-as-secondary`, {}),
    );
  }

  async markAsEssential(tourId: string, keyPointId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/mark-as-essential`, {}),
    );
  }

  async addAlternative(tourId: string, keyPointId: string, dto: SaveAlternativeDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/alternatives`, dto),
    );
  }

  async changeAlternative(
    tourId: string,
    keyPointId: string,
    alternativeId: string,
    dto: SaveAlternativeDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/alternatives/${alternativeId}`,
        dto,
      ),
    );
  }

  // The position is counted from 1, the highest priority.
  async moveAlternative(
    tourId: string,
    keyPointId: string,
    alternativeId: string,
    dto: MoveAlternativeDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/alternatives/${alternativeId}/position`,
        dto,
      ),
    );
  }

  async removeAlternative(
    tourId: string,
    keyPointId: string,
    alternativeId: string,
  ): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/alternatives/${alternativeId}`,
      ),
    );
  }

  // The fields and the audio go together in one request, as the server expects a form.
  async addNarrationTake(
    tourId: string,
    keyPointId: string,
    dto: AddNarrationTakeDto,
    audio: File,
  ): Promise<void> {
    const body = new FormData();
    body.append('isRecorded', String(dto.isRecorded));
    body.append('durationInSeconds', String(dto.durationInSeconds));
    body.append('transcript', dto.transcript);
    body.append('audio', audio);
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${tourId}/key-points/${keyPointId}/narration/takes`, body),
    );
  }

  // The server speaks the text itself, so only the fields are sent.
  async generateNarrationTake(
    tourId: string,
    keyPointId: string,
    dto: GenerateNarrationTakeDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/narration/generated-takes`,
        dto,
      ),
    );
  }

  async removeNarrationTake(tourId: string, keyPointId: string, takeId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/narration/takes/${takeId}`,
      ),
    );
  }

  async chooseActiveNarrationTake(tourId: string, keyPointId: string, takeId: string): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/narration/active-take/${takeId}`,
        {},
      ),
    );
  }

  async trimNarrationTake(
    tourId: string,
    keyPointId: string,
    takeId: string,
    dto: TrimNarrationTakeDto,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/narration/takes/${takeId}/trim`,
        dto,
      ),
    );
  }

  async removeNarrationTakeTrim(tourId: string, keyPointId: string, takeId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(
        `${BASE_URL}/${tourId}/key-points/${keyPointId}/narration/takes/${takeId}/trim`,
      ),
    );
  }
}

// The fields and the image go together in one request, as the server expects a form.
function keyPointForm(dto: KeyPointDetailsDto, image: File | null): FormData {
  const body = new FormData();
  body.append('name', dto.name);
  body.append('description', dto.description);
  if (dto.secret !== null) {
    body.append('secret', dto.secret);
  }
  body.append('latitude', String(dto.latitude));
  body.append('longitude', String(dto.longitude));
  body.append('isVisibleWithoutPurchase', String(dto.isVisibleWithoutPurchase));
  body.append('tourLengthInKm', String(dto.tourLengthInKm));
  if (image !== null) {
    body.append('image', image);
  }
  return body;
}
