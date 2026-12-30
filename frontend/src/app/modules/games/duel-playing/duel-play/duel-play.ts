import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { repeatEvery } from '../../../../shared/position/repeat-every';
import { serverMessage } from '../../../../shared/util/server-message';
import { DuelDto } from '../../api/games-api-types';
import { DuelPlaying } from '../duel-playing';

// The duel page: the code and the wait for the opponent, then the start of the duel, or the
// end of a duel that was cancelled or expired.
@Component({
  imports: [RouterLink],
  selector: 'app-duel-play',
  templateUrl: './duel-play.html',
  styleUrl: './duel-play.scss',
})
export class DuelPlay {
  readonly id = input.required<string>();
  private readonly auth = inject(Auth);
  private readonly duelPlaying = inject(DuelPlaying);

  protected readonly user = this.auth.user;
  protected readonly isExplorer = computed(() => this.user()?.roles.includes('explorer') ?? false);

  protected readonly duel = httpResource<DuelDto>(() =>
    this.isExplorer() ? `/api/games/duels/${this.id()}` : undefined,
  );

  // The server answers 404 to an explorer who is not in the duel.
  protected readonly notFound = computed(() => {
    const error = this.duel.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly pending = signal(false);
  protected readonly confirmingCancel = signal(false);
  protected readonly cancelError = signal<string | null>(null);

  // Every second the page reads the duel again while it is open, so the creator sees when the
  // opponent joins or the duel expires. It runs right away too, so it is declared after the
  // resource it reloads.
  private readonly check = repeatEvery(1000, () => this.readAgain());

  protected async cancel(): Promise<void> {
    this.pending.set(true);
    this.cancelError.set(null);
    try {
      await this.duelPlaying.cancel(this.id());
      this.confirmingCancel.set(false);
      this.duel.reload();
    } catch (failure) {
      this.cancelError.set(serverMessage(failure, 'Duel nije moguće otkazati.'));
    } finally {
      this.pending.set(false);
    }
  }

  // One tick of the timer. A failed read waits for "Pokušaj ponovo", and a duel that is no
  // longer open does not change again on this page, so the check stops.
  private readAgain(): void {
    if (this.duel.error()) return;
    if (this.duel.hasValue() && this.duel.value().state !== 'Open') {
      this.check.stop();
      return;
    }
    this.duel.reload();
  }
}
