import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { repeatEvery } from '../../../../shared/position/repeat-every';
import { serverMessage } from '../../../../shared/util/server-message';
import { DuelDto } from '../../api/games-api-types';
import { DuelPlaying } from '../duel-playing';
import { DuelQuestion } from '../duel-question/duel-question';
import { DuelScoreboard } from '../duel-scoreboard/duel-scoreboard';

// The duel page: the code and the wait for the opponent, then the rounds of the duel and its
// outcome, or the end of a duel that was cancelled or expired.
@Component({
  imports: [RouterLink, DuelQuestion, DuelScoreboard],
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
  protected readonly confirmingSurrender = signal(false);
  protected readonly surrenderError = signal<string | null>(null);

  // The client clock, set on every tick of the check, so the countdown moves with the reads.
  private readonly now = signal(Date.now());

  private readonly data = computed(() => (this.duel.hasValue() ? this.duel.value() : undefined));
  protected readonly round = computed(() => this.data()?.round ?? null);

  // The score and the name are seen from the signed-in player: their own score comes first.
  private readonly isCreator = computed(() => this.data()?.creatorId === this.user()?.id);
  protected readonly playerScore = computed(() => {
    const data = this.data();
    if (!data) return 0;
    return this.isCreator() ? data.creatorScore : data.opponentScore;
  });
  protected readonly otherScore = computed(() => {
    const data = this.data();
    if (!data) return 0;
    return this.isCreator() ? data.opponentScore : data.creatorScore;
  });
  protected readonly otherId = computed(() => {
    const data = this.data();
    return (this.isCreator() ? data?.opponentId : data?.creatorId) ?? null;
  });
  protected readonly otherName = computed(() => {
    const data = this.data();
    const email = this.isCreator() ? data?.opponentEmail : data?.creatorEmail;
    return email ?? 'Protivnik';
  });

  // Seconds to the deadline of the running round; null in the pause between rounds.
  protected readonly secondsLeft = computed(() => {
    const deadline = this.round()?.deadline;
    if (!deadline) return null;
    return Math.max(0, Math.ceil((Date.parse(deadline) - this.now()) / 1000));
  });

  // The checked options belong to one round, so a new round starts with none.
  private readonly selection = signal<{ round: number; options: number[] }>({
    round: 0,
    options: [],
  });
  protected readonly selected = computed(() => {
    const selection = this.selection();
    return selection.round === this.round()?.number ? selection.options : [];
  });

  // The answer sent in a round: error is null when the server took it, or its message when it
  // refused it. Until the next read shows the answer, this keeps the options locked.
  private readonly sent = signal<{ round: number; error: string | null } | null>(null);
  private readonly sentThisRound = computed(() => {
    const sent = this.sent();
    return sent !== null && sent.round === this.round()?.number ? sent : null;
  });
  protected readonly answerError = computed(() => this.sentThisRound()?.error ?? null);
  protected readonly answered = computed(() => {
    const round = this.round();
    const sent = this.sentThisRound();
    return (
      (round !== null && round.playerSelection !== null) || (sent !== null && sent.error === null)
    );
  });
  protected readonly timeUp = computed(() => !this.answered() && this.secondsLeft() === 0);
  protected readonly locked = computed(() => {
    const round = this.round();
    return (
      round === null ||
      round.hasEnded ||
      this.pending() ||
      this.answered() ||
      this.timeUp() ||
      this.answerError() !== null
    );
  });

  // The options shown as checked: the answer the server holds, else the player's own choice
  // while the round runs.
  protected readonly shownSelection = computed(() => {
    const round = this.round();
    if (!round) return [];
    return round.playerSelection ?? (round.hasEnded ? [] : this.selected());
  });

  protected readonly roundResult = computed(() => {
    const round = this.round();
    if (!round?.hasEnded) return '';
    if (round.winnerId === null) return 'Rundu nije dobio niko.';
    return round.winnerId === this.user()?.id ? 'Dobili ste rundu.' : 'Protivnik je dobio rundu.';
  });

  protected readonly outcomeTitle = computed(() => {
    const data = this.data();
    const me = this.user()?.id;
    const score = `${this.playerScore()} : ${this.otherScore()}`;
    if (!data) return '';
    if (data.surrenderedBy !== null && data.surrenderedBy !== me) return 'Protivnik se predao';
    if (data.winnerId === null) return `Nerešeno ${score}`;
    return data.winnerId === me ? `Pobedio si ${score}` : `Izgubio si ${score}`;
  });
  protected readonly outcomeNote = computed(() => {
    const data = this.data();
    if (!data || data.surrenderedBy === null) return null;
    return data.surrenderedBy === this.user()?.id
      ? 'Predali ste se.'
      : `Pobeda je vaša, rezultat ${this.playerScore()} : ${this.otherScore()}.`;
  });

  // Every second the page reads the duel again while it is open or in progress, so both players
  // see when the opponent joins, answers, or a round ends. It runs right away too, so it is
  // declared after the resource it reloads.
  private readonly check = repeatEvery(1000, () => this.readAgain());

  protected toggle(index: number): void {
    const round = this.round();
    if (!round || this.locked()) return;
    const selected = this.selected();
    const options = selected.includes(index)
      ? selected.filter((option) => option !== index)
      : [...selected, index];
    this.selection.set({ round: round.number, options });
  }

  protected async answer(): Promise<void> {
    const round = this.round();
    if (!round || this.locked() || this.selected().length === 0) return;
    this.pending.set(true);
    try {
      await this.duelPlaying.answer(this.id(), { selectedOptions: this.selected() });
      this.sent.set({ round: round.number, error: null });
      this.duel.reload();
    } catch (failure) {
      this.sent.set({
        round: round.number,
        error: serverMessage(failure, 'Odgovor nije primljen.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  protected async surrender(): Promise<void> {
    this.pending.set(true);
    this.surrenderError.set(null);
    try {
      await this.duelPlaying.surrender(this.id());
      this.confirmingSurrender.set(false);
      this.duel.reload();
    } catch (failure) {
      this.surrenderError.set(serverMessage(failure, 'Predaja nije uspela.'));
    } finally {
      this.pending.set(false);
    }
  }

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

  // One tick of the timer. A failed read waits for "Pokušaj ponovo", and a duel that is
  // finished, cancelled or expired does not change again on this page, so the check stops.
  private readAgain(): void {
    this.now.set(Date.now());
    if (this.duel.error()) return;
    const state = this.data()?.state;
    if (state !== undefined && state !== 'Open' && state !== 'InProgress') {
      this.check.stop();
      return;
    }
    this.duel.reload();
  }
}
