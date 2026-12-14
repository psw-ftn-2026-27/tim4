import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { form, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TreasureHuntContentDto } from '../../api/games-api-types';
import { TreasureHuntAuthoring } from '../treasure-hunt-authoring';
import { TreasureHuntForm, TreasureHuntFormValue } from '../treasure-hunt-form/treasure-hunt-form';

@Component({
  imports: [RouterLink, TreasureHuntForm],
  selector: 'app-create-treasure-hunt',
  styleUrl: './create-treasure-hunt.scss',
  templateUrl: './create-treasure-hunt.html',
})
export class CreateTreasureHunt {
  private readonly authoring = inject(TreasureHuntAuthoring);
  private readonly router = inject(Router);

  // A new hunt starts with the quiz and the two location challenges it needs at least.
  protected readonly form = form(
    signal<TreasureHuntFormValue>({
      name: '',
      description: '',
      xpReward: null,
      quiz: { location: null, rangeInMeters: null, questions: [] },
      locationChallenges: [
        {
          start: null,
          hiddenLocations: [{ location: null, image: null, pointId: null, imageAddress: null }],
        },
        {
          start: null,
          hiddenLocations: [{ location: null, image: null, pointId: null, imageAddress: null }],
        },
      ],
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

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async save(content: TreasureHuntContentDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.authoring.create(content);
      await this.router.navigate(['/games/admin/treasure-hunts']);
    } catch (failure) {
      // The host refuses a request over 6 MB before the module sees it, and all photos travel in
      // this one request.
      if (failure instanceof HttpErrorResponse && failure.status === 413) {
        this.error.set('Fotografije zajedno prelaze 6 MB. Izaberite manje fotografije.');
      } else {
        this.error.set(serverMessage(failure, 'Potraga nije sačuvana.'));
      }
    } finally {
      this.pending.set(false);
    }
  }
}
