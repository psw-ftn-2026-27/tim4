import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { CoordinatesDto } from '../../../../shared/api/coordinates-dto';
import { LocationMap, MapCoordinates, MapLocation } from '../../../../shared/map/location-map';
import { PositionSimulation } from '../../../../shared/position/position-simulation';
import { repeatEvery } from '../../../../shared/position/repeat-every';
import { formatKm, formatProgress } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActiveTourDto,
  ExecutionNarrationDto,
  NarrationStatus,
  TourExecutionDto,
} from '../../api/exploration-api-types';
import { NarrationPlayer } from '../narration-player/narration-player';
import { TourExecutions } from '../tour-executions';

// The status of a key point's story in the session, as a badge.
export const NARRATION_STATUS_BADGES: Record<NarrationStatus, { label: string; modifier: string }> =
  {
    NoStory: { label: '— Bez priče', modifier: 'badge--muted' },
    Unreached: { label: '○ Nedostignuta', modifier: 'badge--muted' },
    NotListened: { label: '♪ Nepreslušana', modifier: 'badge--draft' },
    Listened: { label: '✓ Preslušana', modifier: 'badge--success' },
  };

// The active tour screen. It asks the server for the tourist's tour in progress, so it shows
// the same after a refresh or a return. On a walk the map is the screen, as in navigation apps:
// it fills the page and the rest floats over it. On top, where to go next and how far along the
// roads; when a key point is reached, its secret opens over the map; the secrets found so far
// wait in a drawer; leaving the tour is in the menu.
@Component({
  imports: [LocationMap, NarrationPlayer, RouterLink],
  selector: 'app-active-tour',
  styleUrl: './active-tour.scss',
  templateUrl: './active-tour.html',
})
export class ActiveTour {
  protected readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly positionSimulation = inject(PositionSimulation);
  private readonly tourExecutions = inject(TourExecutions);

  // Only a tourist has a tour in progress and a position, so the requests are made only for one.
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  // The server answers 204 No Content when no tour is in progress, so the value is null.
  protected readonly activeTour = httpResource<ActiveTourDto | null>(() =>
    this.isExplorer() ? '/api/exploration/tour-executions/active' : undefined,
  );

  // The server answers 204 No Content when the tourist has no position, so the value is null.
  protected readonly position = httpResource<CoordinatesDto | null>(() =>
    this.isExplorer() ? '/api/positions/mine' : undefined,
  );

  // Set once a check completes the tour. The session is no longer in progress, so the page
  // reads it by its ID instead of through the active tour.
  protected readonly completedExecutionId = signal<string | null>(null);

  protected readonly completedExecution = httpResource<TourExecutionDto>(() => {
    const id = this.completedExecutionId();
    return id === null ? undefined : `/api/exploration/tour-executions/${id}`;
  });

  // The session whose stories are read: the tour in progress, or the one just completed, whose
  // last key point's story can still be heard.
  private readonly executionId = computed(() => {
    const completed = this.completedExecutionId();
    if (completed !== null) {
      return completed;
    }
    return this.activeTour.hasValue() ? (this.activeTour.value()?.executionId ?? null) : null;
  });

  // Every key point of the tour with the status of its story; a story comes with its audio only
  // once the tourist may hear it.
  protected readonly narrations = httpResource<ExecutionNarrationDto[]>(() => {
    const id = this.executionId();
    return id === null ? undefined : `/api/exploration/tour-executions/${id}/narrations`;
  });

  protected readonly statusBadges = NARRATION_STATUS_BADGES;
  protected readonly storiesOpen = signal(false);
  protected readonly listenError = signal<string | null>(null);

  // The key point whose story the tourist chose to hear from the list.
  private readonly playingKeyPointId = signal<string | null>(null);

  // Set on arriving at a key point: the key points whose stories the tourist could already hear.
  // The story that becomes playable once the stories are read again is the reached point's.
  private readonly playableBeforeArrival = signal<Set<string> | null>(null);

  // The reached point's story, which starts by itself in the mini-player.
  private readonly arrivalStory = computed(() => {
    const before = this.playableBeforeArrival();
    if (before === null) {
      return null;
    }
    return (
      this.narrations
        .value()
        ?.find((narration) => narration.story !== null && !before.has(narration.keyPointId)) ?? null
    );
  });

  // The story in the mini-player: the one just reached, or the one chosen from the list.
  protected readonly playing = computed(
    () => this.arrivalStory() ?? this.playableStory(this.playingKeyPointId()),
  );

  // The key points that have a story, and how many of them the tourist has heard to the end.
  protected readonly storyCount = computed(
    () => this.narrations.value()?.filter((story) => story.status !== 'NoStory').length ?? 0,
  );
  protected readonly listenedCount = computed(
    () => this.narrations.value()?.filter((story) => story.status === 'Listened').length ?? 0,
  );

  // The story of the last reached key point, offered on the finished tour's summary.
  protected readonly lastStory = computed(() => {
    const completed = this.completedExecution.hasValue() ? this.completedExecution.value() : null;
    return this.playableStory(completed?.reachedKeyPoints.at(-1)?.id ?? null);
  });

  protected readonly pending = signal(false);
  protected readonly positionError = signal<string | null>(null);
  protected readonly checkError = signal<string | null>(null);
  protected readonly abandonError = signal<string | null>(null);

  // True while the section that confirms abandoning the tour is open.
  protected readonly confirmingAbandon = signal(false);

  // True once a check reached a key point, until the tourist closes its secret.
  private readonly justReached = signal(false);

  // The "next point" card covers the map's left side (26rem and its margin), so the view is
  // fitted to the right of it.
  protected readonly nextCardWidth = 26 * 16 + 16;

  protected readonly menuOpen = signal(false);
  protected readonly secretsOpen = signal(false);

  // Metres along the roads from the position to the next key point, as the map reports them.
  protected readonly routeMeters = signal<number | null>(null);
  protected readonly distanceText = computed(() => {
    const meters = this.routeMeters();
    return meters === null ? null : formatKm(meters / 1000);
  });
  // About 5 km/h on foot.
  protected readonly minutes = computed(() => {
    const meters = this.routeMeters();
    return meters === null ? null : Math.max(1, Math.round(meters / 83));
  });

  // True while a check is on its way; the timer does not wait for the previous request.
  private readonly checking = signal(false);

  protected readonly savedPosition = computed(() =>
    this.position.hasValue() ? this.position.value() : null,
  );

  // Reached points are green with a tick, the next one stands out, the rest wait in grey.
  protected readonly mapLocations = computed<MapLocation[]>(() => {
    const active = this.activeTour.hasValue() ? this.activeTour.value() : null;
    if (active === null) {
      return [];
    }
    const reached = new Set(active.reachedKeyPoints.map((keyPoint) => keyPoint.id));
    return active.keyPoints.map((keyPoint, index) => ({
      latitude: keyPoint.latitude,
      longitude: keyPoint.longitude,
      name: keyPoint.name,
      label: reached.has(keyPoint.id)
        ? `✓ ${index + 1}`
        : keyPoint.id === active.nextKeyPointId
          ? `${index + 1}. ${keyPoint.name}`
          : String(index + 1),
      tone: reached.has(keyPoint.id)
        ? 'owned'
        : keyPoint.id === active.nextKeyPointId
          ? 'next'
          : 'muted',
    }));
  });

  protected readonly progress = computed(() => {
    const active = this.activeTour.hasValue() ? this.activeTour.value() : null;
    return active === null
      ? '0%'
      : formatProgress(active.reachedKeyPointCount, active.keyPoints.length);
  });

  // The next key point is the map's target, so the map draws the route from the position to it.
  protected readonly nextKeyPoint = computed(() => {
    const active = this.activeTour.hasValue() ? this.activeTour.value() : null;
    return active?.keyPoints.find((keyPoint) => keyPoint.id === active.nextKeyPointId) ?? null;
  });

  // The newly reached key point is the last one in the reloaded active tour, so the notice
  // waits until the reload has finished.
  protected readonly reachedKeyPoint = computed(() => {
    if (!this.justReached() || this.activeTour.status() !== 'resolved') {
      return null;
    }
    return this.activeTour.value()?.reachedKeyPoints.at(-1) ?? null;
  });

  // Every 10 seconds the page sends the last saved position, so the tourist reaches a key point
  // without another click. It runs right away too, so it is declared after everything it reads.
  private readonly check = repeatEvery(10_000, () => this.checkSavedPosition());

  // The story of the newly reached key point, offered with its secret when it did not start by
  // itself because another story was playing on arrival.
  protected readonly waitingStory = computed(() =>
    this.playing() === null ? this.playableStory(this.reachedKeyPoint()?.id ?? null) : null,
  );

  protected closeReached(): void {
    this.justReached.set(false);
  }

  // Opening a story also closes the secret over the map, so the map stays in view while it plays.
  protected listen(keyPointId: string): void {
    this.listenError.set(null);
    this.justReached.set(false);
    this.playableBeforeArrival.set(null);
    this.playingKeyPointId.set(keyPointId);
  }

  protected closePlayer(): void {
    this.playableBeforeArrival.set(null);
    this.playingKeyPointId.set(null);
  }

  // On arriving at a key point its story starts by itself, unless another story is playing: the
  // tourist hears that one to the end and starts the new one from the list.
  private startStoryOnArrival(): void {
    const narrations = this.narrations.value();
    if (narrations === undefined || this.playing() !== null) {
      return;
    }
    const playable = narrations.filter((narration) => narration.story !== null);
    this.playableBeforeArrival.set(new Set(playable.map((narration) => narration.keyPointId)));
  }

  // The player raises the seconds heard once a playback ends; the status of the story changes,
  // so the stories are read again.
  protected async recordListening(keyPointId: string, listenedSeconds: number): Promise<void> {
    const executionId = this.executionId();
    if (executionId === null) {
      return;
    }
    try {
      await this.tourExecutions.recordListening(executionId, { keyPointId, listenedSeconds });
      this.narrations.reload();
    } catch (failure) {
      this.listenError.set(serverMessage(failure, 'Slušanje priče nije zabeleženo.'));
    }
  }

  private playableStory(keyPointId: string | null): ExecutionNarrationDto | null {
    if (keyPointId === null) {
      return null;
    }
    const narration = this.narrations.value()?.find((story) => story.keyPointId === keyPointId);
    return narration?.story ? narration : null;
  }

  protected reload(): void {
    this.activeTour.reload();
    this.position.reload();
  }

  // A click on the map saves the position; the marker moves only once the resource reloads.
  protected async setPosition(coordinates: MapCoordinates): Promise<void> {
    const active = this.activeTour.hasValue() ? this.activeTour.value() : null;
    if (active === null || this.pending()) {
      return;
    }
    this.pending.set(true);
    this.positionError.set(null);
    this.checkError.set(null);
    this.routeMeters.set(null);
    try {
      await this.positionSimulation.setPosition(coordinates);
      this.position.reload();
      // A click also checks at once, so the tourist does not wait for the next tick.
      await this.checkPosition(coordinates, active.executionId);
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Poziciju nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
    }
  }

  // After abandoning, the tourist returns to the details of the abandoned tour, where it can be
  // started again as a new session.
  protected async abandon(tourId: string): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.abandonError.set(null);
    try {
      await this.tourExecutions.abandon();
      await this.router.navigate(['/exploration/tours', tourId]);
    } catch (failure) {
      this.abandonError.set(serverMessage(failure, 'Turu nije moguće napustiti.'));
    } finally {
      this.pending.set(false);
    }
  }

  // One tick of the timer: nothing is sent until the tour in progress and the position are known.
  private async checkSavedPosition(): Promise<void> {
    const active = this.activeTour.hasValue() ? this.activeTour.value() : null;
    const position = this.savedPosition();
    if (active === null || position === null) {
      return;
    }
    await this.checkPosition(position, active.executionId);
  }

  // Sends the coordinates; the server decides whether the next key point is reached.
  private async checkPosition(coordinates: MapCoordinates, executionId: string): Promise<void> {
    if (this.checking()) {
      return;
    }
    this.checking.set(true);
    try {
      const result = await this.tourExecutions.checkPosition({
        latitude: coordinates.latitude,
        longitude: coordinates.longitude,
      });
      if (result.outcome === 'ReachedKeyPoint') {
        this.justReached.set(true);
        this.startStoryOnArrival();
        this.activeTour.reload();
        this.narrations.reload();
      } else if (result.outcome === 'CompletedTour') {
        this.check.stop();
        this.startStoryOnArrival();
        this.completedExecutionId.set(executionId);
        this.narrations.reload();
      }
    } catch (failure) {
      this.checkError.set(serverMessage(failure, 'Provera pozicije nije uspela.'));
    } finally {
      this.checking.set(false);
    }
  }
}
