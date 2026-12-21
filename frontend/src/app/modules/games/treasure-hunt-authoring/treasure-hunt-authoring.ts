import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ArchivedHuntDto,
  PublishTreasureHuntDto,
  TreasureHuntContentDto,
} from '../api/games-api-types';

const BASE_URL = '/api/games/treasure-hunts';

@Injectable({ providedIn: 'root' })
export class TreasureHuntAuthoring {
  private readonly http = inject(HttpClient);

  create(content: TreasureHuntContentDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, this.toFormData(content)));
  }

  async edit(id: string, content: TreasureHuntContentDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, this.toFormData(content)));
  }

  async publish(id: string, dto: PublishTreasureHuntDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, dto));
  }

  async retire(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/retire`, null));
  }

  archive(id: string): Promise<ArchivedHuntDto> {
    return firstValueFrom(this.http.post<ArchivedHuntDto>(`${BASE_URL}/${id}/archive`, null));
  }

  async remove(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }

  // The whole hunt, with the photos of all hidden points, goes in one multipart request. The
  // field names match the server's form: a nested field is "quiz.latitude", an item of a list is
  // "locationChallenges[0].startLatitude". A hidden point sends either its new photo (image) or
  // the existing point whose stored photo it keeps (pointId); an empty value is left out.
  private toFormData(content: TreasureHuntContentDto): FormData {
    const request = new FormData();
    request.append('name', content.name);
    request.append('description', content.description);
    request.append('xpReward', String(content.xpReward));

    request.append('quiz.latitude', String(content.quiz.latitude));
    request.append('quiz.longitude', String(content.quiz.longitude));
    request.append('quiz.rangeInMeters', String(content.quiz.rangeInMeters));
    (content.quiz.questions ?? []).forEach((question, questionIndex) => {
      const questionField = `quiz.questions[${questionIndex}]`;
      request.append(`${questionField}.text`, question.text);
      (question.options ?? []).forEach((option, optionIndex) => {
        const optionField = `${questionField}.options[${optionIndex}]`;
        request.append(`${optionField}.text`, option.text);
        request.append(`${optionField}.isCorrect`, String(option.isCorrect));
      });
    });

    (content.locationChallenges ?? []).forEach((challenge, challengeIndex) => {
      const challengeField = `locationChallenges[${challengeIndex}]`;
      if (challenge.startLatitude !== null && challenge.startLongitude !== null) {
        request.append(`${challengeField}.startLatitude`, String(challenge.startLatitude));
        request.append(`${challengeField}.startLongitude`, String(challenge.startLongitude));
      }
      (challenge.hiddenLocations ?? []).forEach((point, pointIndex) => {
        const pointField = `${challengeField}.hiddenLocations[${pointIndex}]`;
        if (point.latitude !== null && point.longitude !== null) {
          request.append(`${pointField}.latitude`, String(point.latitude));
          request.append(`${pointField}.longitude`, String(point.longitude));
        }
        if (point.image !== null) {
          request.append(`${pointField}.image`, point.image);
        }
        if (point.pointId !== null) {
          request.append(`${pointField}.pointId`, point.pointId);
        }
      });
    });
    return request;
  }
}
