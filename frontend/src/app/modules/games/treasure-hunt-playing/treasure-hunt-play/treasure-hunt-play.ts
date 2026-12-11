import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { CoordinatesDto } from '../../../../shared/api/coordinates-dto';
import { PageResult } from '../../../../shared/api/page-result';
import { LocationMap, MapArea, MapLocation } from '../../../../shared/map/location-map';
import { PositionSimulation } from '../../../../shared/position/position-simulation';
import { formatDateTime, formatMinutes } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  LeaderboardEntryDto,
  PlayerTitle,
  TreasureHuntPlayDto,
} from '../../api/games-api-types';
import { HuntLeaderboard, LeaderboardRow } from '../hunt-leaderboard/hunt-leaderboard';
import { TreasureHuntPlaying } from '../treasure-hunt-playing';

const PAGE_SIZE = 20;

export const TITLE_LABELS: Record<PlayerTitle, string> = {
  Beginner: 'Početnik',
  Explorer: 'Istraživač',
  Adventurer: 'Avanturista',
  Champion: 'Šampion',
};

// The server writes a duration (TimeSpan) as "[d.]hh:mm:ss[.fffffff]"; format.ts takes minutes.
function durationText(value: string): string {
  const match = /^(?:(\d+)\.)?(\d+):(\d+):(\d+(?:\.\d+)?)$/.exec(value);
  if (!match) {
    return value;
  }
  const [, days, hours, minutes, seconds] = match;
  return formatMinutes(
    Number(days ?? 0) * 24 * 60 + Number(hours) * 60 + Number(minutes) + Number(seconds) / 60,
  );
}

@Component({
  imports: [HuntLeaderboard, LocationMap, RouterLink],
  selector: 'app-treasure-hunt-play',
  templateUrl: './treasure-hunt-play.html',
  styleUrl: './treasure-hunt-play.scss',
})
export class TreasureHuntPlay {
  readonly id = input.required<string>();
  private readonly auth = inject(Auth);
  private readonly playing = inject(TreasureHuntPlaying);
  private readonly simulation = inject(PositionSimulation);

  protected readonly user = this.auth.user;
  protected readonly isExplorer = computed(() => this.user()?.roles.includes('explorer') ?? false);
  protected readonly hunt = httpResource<TreasureHuntPlayDto>(() =>
    this.isExplorer() ? `/api/games/treasure-hunts/${this.id()}/play` : undefined,
  );
  protected readonly leaderboardPage = signal(1);
  protected readonly leaderboard = httpResource<PageResult<LeaderboardEntryDto>>(() =>
    this.isExplorer()
      ? `/api/games/treasure-hunts/${this.id()}/leaderboard?page=${this.leaderboardPage()}&pageSize=${PAGE_SIZE}`
      : undefined,
  );
  protected readonly position = httpResource<CoordinatesDto | null>(() =>
    this.isExplorer() ? '/api/positions/mine' : undefined,
  );

  protected readonly huntMissing = computed(() => {
    const error = this.hunt.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly pending = signal(false);
  protected readonly cartAdded = signal(false);
  protected readonly feedback = signal<string | null>(null);
  protected readonly positionError = signal<string | null>(null);
  protected readonly cartError = signal<string | null>(null);
  protected readonly startError = signal<string | null>(null);
  protected readonly answerError = signal<string | null>(null);
  protected readonly checkError = signal<{ pointId: string; message: string } | null>(null);
  protected readonly confirmingAbandon = signal(false);
  protected readonly abandonError = signal<string | null>(null);

  protected readonly busy = computed(
    () => this.pending() || this.hunt.isLoading() || this.position.isLoading(),
  );
  protected readonly savedPosition = computed(() =>
    this.position.hasValue() ? this.position.value() : null,
  );
  protected readonly canSendPosition = computed(() => !this.busy() && this.savedPosition() !== null);

  // The latest attempt in progress or completed; an abandoned one shows the same view as before
  // the first start, with a notice.
  protected readonly attempt = computed(() => {
    const attempt = this.hunt.hasValue() ? this.hunt.value().attempt : null;
    return attempt?.status === 'Abandoned' ? null : attempt;
  });
  protected readonly isAbandoned = computed(
    () => this.hunt.hasValue() && this.hunt.value().attempt?.status === 'Abandoned',
  );
  protected readonly quiz = computed(() => this.attempt()?.quiz ?? null);

  // "Pokušaj ponovo" after a failed round only shows the first question again; the server starts
  // the new round when the answer to it arrives.
  protected readonly retrying = signal(false);
  protected readonly selected = signal<number[]>([]);
  protected readonly questionIndex = computed(() => {
    const quiz = this.quiz();
    if (!quiz) return null;
    if (quiz.isRoundFailed) return this.retrying() ? 0 : null;
    return quiz.answeredCount < quiz.questions.length ? quiz.answeredCount : null;
  });
  protected readonly question = computed(() => {
    const index = this.questionIndex();
    return index === null ? null : (this.quiz()?.questions[index] ?? null);
  });

  // The location challenge being solved: the first unlocked one that is not solved yet.
  protected readonly currentChallenge = computed(
    () => this.attempt()?.locationChallenges.find((challenge) => !challenge.isSolved) ?? null,
  );
  protected readonly solvedChallenges = computed(
    () => this.attempt()?.locationChallenges.filter((challenge) => challenge.isSolved) ?? [],
  );
  protected readonly foundCount = computed(
    () => this.currentChallenge()?.points.filter((point) => point.isFound).length ?? 0,
  );

  protected readonly locations = computed<MapLocation[]>(() => {
    const startPoint = this.hunt.hasValue() ? this.hunt.value().startPoint : null;
    return startPoint
      ? [
          {
            name: 'Početna tačka potrage',
            latitude: startPoint.latitude,
            longitude: startPoint.longitude,
            label: '⌖ Start',
            tone: 'location',
          },
        ]
      : [];
  });
  // The range of the start point, while the hunt is not started yet.
  protected readonly area = computed<MapArea | null>(() => {
    const startPoint = this.hunt.hasValue() ? this.hunt.value().startPoint : null;
    return startPoint && !this.attempt()
      ? {
          latitude: startPoint.latitude,
          longitude: startPoint.longitude,
          radiusMeters: startPoint.rangeInMeters,
        }
      : null;
  });

  protected readonly leaderboardRows = computed<LeaderboardRow[]>(() => {
    if (!this.leaderboard.hasValue()) return [];
    const offset = (this.leaderboardPage() - 1) * PAGE_SIZE;
    const userId = this.user()?.id;
    return this.leaderboard.value().items.map((entry, index) => ({
      rank: offset + index + 1,
      name: entry.email ?? 'Nepoznat korisnik',
      durationText: durationText(entry.duration),
      completedAtText: formatDateTime(entry.completedAt),
      isOwn: entry.userId === userId,
    }));
  });
  protected readonly leaderboardPageCount = computed(() =>
    Math.ceil((this.leaderboard.hasValue() ? this.leaderboard.value().totalCount : 0) / PAGE_SIZE),
  );

  protected readonly titleLabels = TITLE_LABELS;
  protected readonly durationText = durationText;
  protected readonly formatDateTime = formatDateTime;

  protected async setPosition(coordinates: CoordinatesDto): Promise<void> {
    if (this.pending()) return;
    await this.perform(
      async () => {
        await this.simulation.setPosition(coordinates);
        this.position.reload();
      },
      'Poziciju nije moguće sačuvati.',
      (message) => this.positionError.set(message),
    );
  }

  protected async addToCart(): Promise<void> {
    await this.perform(
      async () => {
        await this.playing.addToCart(this.id());
        this.cartAdded.set(true);
      },
      'Potragu nije moguće dodati u korpu.',
      (message) => this.cartError.set(message),
    );
  }

  protected async start(): Promise<void> {
    const coordinates = this.savedPosition();
    if (!this.canSendPosition() || !coordinates) return;
    await this.perform(
      async () => {
        await this.playing.start(this.id(), coordinates);
        this.feedback.set('Potraga je započeta.');
        this.hunt.reload();
      },
      'Potragu nije moguće započeti.',
      (message) => this.startError.set(message),
    );
  }

  protected toggle(index: number): void {
    this.selected.update((selected) =>
      selected.includes(index)
        ? selected.filter((option) => option !== index)
        : [...selected, index],
    );
  }

  protected retry(): void {
    this.feedback.set(null);
    this.retrying.set(true);
  }

  protected async answer(questionId: string): Promise<void> {
    if (this.selected().length === 0) return;
    await this.perform(
      async () => {
        await this.playing.answer(this.id(), questionId, { selectedOptions: this.selected() });
        this.selected.set([]);
        this.retrying.set(false);
        this.hunt.reload();
      },
      'Odgovor nije sačuvan.',
      (message) => this.answerError.set(message),
    );
  }

  protected async check(pointId: string): Promise<void> {
    const coordinates = this.savedPosition();
    if (!this.canSendPosition() || !coordinates) return;
    await this.perform(
      async () => {
        await this.playing.check(this.id(), pointId, coordinates);
        this.feedback.set('Mesto je pronađeno.');
        this.hunt.reload();
        this.leaderboard.reload();
      },
      'Provera lokacije nije uspela.',
      (message) => this.checkError.set({ pointId, message }),
    );
  }

  protected async abandon(): Promise<void> {
    await this.perform(
      async () => {
        await this.playing.abandon(this.id());
        this.confirmingAbandon.set(false);
        this.hunt.reload();
      },
      'Potragu nije moguće napustiti.',
      (message) => this.abandonError.set(message),
    );
  }

  protected changeLeaderboardPage(page: number): void {
    this.leaderboardPage.set(page);
  }

  private async perform(
    action: () => Promise<void>,
    fallback: string,
    showError: (message: string) => void,
  ): Promise<void> {
    this.positionError.set(null);
    this.cartError.set(null);
    this.startError.set(null);
    this.answerError.set(null);
    this.checkError.set(null);
    this.abandonError.set(null);
    this.feedback.set(null);
    this.pending.set(true);
    try {
      await action();
    } catch (failure) {
      // A rejection may mean the attempt changed meanwhile (completed, abandoned, the deadline
      // passed), so the page reads it again.
      if (
        failure instanceof HttpErrorResponse &&
        (failure.status === 400 || failure.status === 409)
      ) {
        this.hunt.reload();
      }
      showError(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
    }
  }
}
