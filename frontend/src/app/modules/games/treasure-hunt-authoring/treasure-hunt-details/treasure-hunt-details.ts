import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { form, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { TreasureHuntContentDto, TreasureHuntDetailsDto } from '../../api/games-api-types';
import { STATUS_LABELS } from '../../quiz-authoring/challenge-list/challenge-list';
import { TreasureHuntAuthoring } from '../treasure-hunt-authoring';
import { TreasureHuntForm, TreasureHuntFormValue } from '../treasure-hunt-form/treasure-hunt-form';

// One hunt with all its challenges in order; a draft is changed here with the same form that
// creates a hunt.
@Component({
  imports: [LocationMap, RouterLink, TreasureHuntForm],
  selector: 'app-treasure-hunt-details',
  styleUrl: './treasure-hunt-details.scss',
  templateUrl: './treasure-hunt-details.html',
})
export class TreasureHuntDetails {
  private readonly authoring = inject(TreasureHuntAuthoring);

  readonly id = input.required<string>();

  protected readonly hunt = httpResource<TreasureHuntDetailsDto>(
    () => `/api/games/treasure-hunts/${this.id()}`,
  );

  protected readonly notFound = computed(() => {
    const failure = this.hunt.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly statusLabels = STATUS_LABELS;

  // The quiz's place, which is the hunt's starting point, as the one pin of its map.
  protected readonly quizLocation = computed<MapLocation[]>(() => {
    const hunt = this.hunt.value();
    return hunt
      ? [{ latitude: hunt.quiz.latitude, longitude: hunt.quiz.longitude, name: 'Početna tačka' }]
      : [];
  });

  // The pins of each location challenge's map: its start, then its hidden points.
  protected readonly challengeLocations = computed<MapLocation[][]>(() =>
    (this.hunt.value()?.locationChallenges ?? []).map((challenge) => [
      {
        latitude: challenge.startLatitude,
        longitude: challenge.startLongitude,
        name: 'Polazna lokacija',
      },
      ...challenge.hiddenLocations.map((point, index) => ({
        latitude: point.latitude,
        longitude: point.longitude,
        name: `Skrivena tačka ${index + 1}`,
      })),
    ]),
  );

  protected readonly editing = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly form = form(
    signal<TreasureHuntFormValue>({
      name: '',
      description: '',
      xpReward: null,
      quiz: { location: null, rangeInMeters: null, questions: [] },
      locationChallenges: [],
    }),
    (path) => {
      required(path.name, { message: 'Unesite naziv potrage.' });
      required(path.description, { message: 'Unesite opis potrage.' });
      required(path.xpReward, { message: 'Unesite XP za pronalazak blaga.' });
      min(path.xpReward, 1, { message: 'XP za pronalazak blaga mora biti veći od nule.' });
      validate(path.xpReward, ({ value }) => {
        const xp = value();
        return xp === null || Number.isInteger(xp)
          ? null
          : { kind: 'integer', message: 'XP za pronalazak blaga mora biti ceo broj.' };
      });
      required(path.quiz.location, { message: 'Izaberite lokaciju kviza na mapi.' });
      required(path.quiz.rangeInMeters, { message: 'Unesite opseg aktivacije.' });
      validate(path.quiz.rangeInMeters, ({ value }) => {
        const range = value();
        return range === null || (Number.isInteger(range) && range > 0)
          ? null
          : { kind: 'positiveInteger', message: 'Opseg aktivacije mora biti pozitivan ceo broj.' };
      });
    },
  );

  // Fills the form with the saved hunt. Each hidden point keeps its stored photo (pointId) until
  // a new one is chosen for it.
  protected startEdit(hunt: TreasureHuntDetailsDto): void {
    this.error.set(null);
    this.notice.set(null);
    this.form().reset({
      name: hunt.name,
      description: hunt.description,
      xpReward: hunt.xpReward,
      quiz: {
        location: { latitude: hunt.quiz.latitude, longitude: hunt.quiz.longitude },
        rangeInMeters: hunt.quiz.rangeInMeters,
        questions: hunt.quiz.questions.map((question) => ({
          text: question.text,
          options: question.options.map((option) => ({
            text: option.text,
            isCorrect: option.isCorrect,
          })),
        })),
      },
      locationChallenges: hunt.locationChallenges.map((challenge) => ({
        start: { latitude: challenge.startLatitude, longitude: challenge.startLongitude },
        hiddenLocations: challenge.hiddenLocations.map((point) => ({
          location: { latitude: point.latitude, longitude: point.longitude },
          image: null,
          pointId: point.pointId,
          imageAddress: point.imageAddress,
        })),
      })),
    });
    this.editing.set(true);
  }

  protected cancelEdit(): void {
    this.error.set(null);
    this.editing.set(false);
  }

  protected async save(content: TreasureHuntContentDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.authoring.edit(this.id(), content);
      this.hunt.reload();
      this.editing.set(false);
      this.notice.set('Izmene potrage su sačuvane.');
    } catch (failure) {
      // The host refuses a request over 6 MB before the module sees it, and all new photos travel
      // in this one request.
      if (failure instanceof HttpErrorResponse && failure.status === 413) {
        this.error.set('Fotografije zajedno prelaze 6 MB. Izaberite manje fotografije.');
      } else {
        this.error.set(serverMessage(failure, 'Izmene potrage nisu sačuvane.'));
      }
    } finally {
      this.pending.set(false);
    }
  }
}
