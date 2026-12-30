import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { CoordinatesDto } from '../../../../shared/api/coordinates-dto';
import { LocationMap, MapCoordinates, MapLocation } from '../../../../shared/map/location-map';
import { pathLengthKm } from '../../../../shared/map/path-length';
import { PositionSimulation } from '../../../../shared/position/position-simulation';
import { repeatEvery } from '../../../../shared/position/repeat-every';
import { formatKm, formatProgress } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActiveKeyPointDto,
  ActivePlanDto,
  ActiveTourDto,
  ExecutionNarrationDto,
  KeyPointChallengeDto,
  NarrationStatus,
  PlanWarningDto,
  ReachedKeyPointDetailDto,
  ReplanningResultDto,
  StoryState,
  TourExecutionDto,
} from '../../api/exploration-api-types';
import { localNow, withOffset } from '../../tour-planning/plan-form/plan-form';
import { DetailPicture } from '../detail-picture/detail-picture';
import { NarrationPlayer } from '../narration-player/narration-player';
import { ClosedPlace, PlanChanges, reasonLabels } from '../plan-changes/plan-changes';
import { PlanWarnings } from '../plan-warnings/plan-warnings';
import { TourExecutions } from '../tour-executions';

// The status of a key point's story in the session, as a badge.
export const NARRATION_STATUS_BADGES: Record<NarrationStatus, { label: string; modifier: string }> =
  {
    NoStory: { label: '— Bez priče', modifier: 'badge--muted' },
    Unreached: { label: '○ Nedostignuta', modifier: 'badge--muted' },
    NotListened: { label: '♪ Nepreslušana', modifier: 'badge--draft' },
    Listened: { label: '✓ Preslušana', modifier: 'badge--success' },
  };

export const storyStateBadges: Record<StoryState, string> = {
  NotReached: 'badge badge--muted',
  NoChallenge: 'badge badge--published',
  Locked: 'badge badge--draft',
  Unlocked: 'badge badge--success',
};

export const storyStateLabels: Record<StoryState, string> = {
  NotReached: '○ Nedostignuto',
  NoChallenge: '● Bez izazova',
  Locked: '🔒 Zaključano',
  Unlocked: '🔓 Otključano',
};

// The active tour screen. It asks the server for the tourist's tour in progress, so it shows
// the same after a refresh or a return. On a walk the map is the screen, as in navigation apps:
// it fills the page and the rest floats over it. On top, where to go next and how far along the
// roads; when a key point is reached, its story opens over the map, or a note that a challenge
// locks it; the story of the tour waits in a drawer, every key point in order with the state of
// its chapter, where the tourist unlocks a locked chapter and finds the details of a reached
// key point on its image; leaving the tour is in the menu. On the card with the next key point the
// tourist also reports it as closed, answers the warnings about the rest of the plan, and sees what
// a change of the plan did.
@Component({
  imports: [DetailPicture, LocationMap, NarrationPlayer, PlanChanges, PlanWarnings, RouterLink],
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

  // The server answers 204 No Content when no tour is in progress, so the value is null. It reads
  // only the offset of the moment, so every repeated read may send the same one. An answer with the
  // same content keeps the old value, so a repeated read does not draw the map again.
  protected readonly activeTour = httpResource<ActiveTourDto | null>(
    () =>
      this.isExplorer()
        ? `/api/exploration/tour-executions/active?moment=${encodeURIComponent(withOffset(localNow()))}`
        : undefined,
    { equal: hasSameContent },
  );

  // The tour as last read, so a lost connection does not take the map and a playing story away.
  private readonly lastRead = signal<ActiveTourDto | null>(null);
  protected readonly active = computed(() =>
    this.activeTour.hasValue() ? this.activeTour.value() : this.lastRead(),
  );

  // The server answers 204 No Content when the tourist has no position, so the value is null.
  protected readonly position = httpResource<CoordinatesDto | null>(() =>
    this.isExplorer() ? '/api/positions/mine' : undefined,
  );

  // Set once the tour ends: a check completes it, or a change of the plan leaves no places. The
  // session is no longer in progress, so the page reads it by its ID instead of through the
  // active tour.
  protected readonly endedExecutionId = signal<string | null>(null);

  protected readonly endedExecution = httpResource<TourExecutionDto>(() => {
    const id = this.endedExecutionId();
    return id === null ? undefined : `/api/exploration/tour-executions/${id}`;
  });

  // The session whose stories are read: the tour in progress, or the one just ended, whose last
  // key point's story can still be heard.
  private readonly executionId = computed(() => {
    const ended = this.endedExecutionId();
    if (ended !== null) {
      return ended;
    }
    return this.active()?.executionId ?? null;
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

  // The story in the mini-player. It plays only when the tourist chooses it, and the server sends
  // a story only for a key point the tourist has reached.
  protected readonly playing = computed(() => this.playableStory(this.playingKeyPointId()));

  // The key points that have a story, and how many of them the tourist has heard to the end.
  protected readonly storyCount = computed(
    () => this.narrations.value()?.filter((story) => story.status !== 'NoStory').length ?? 0,
  );
  protected readonly listenedCount = computed(
    () => this.narrations.value()?.filter((story) => story.status === 'Listened').length ?? 0,
  );

  // The story of the last reached key point, offered on the finished tour's summary.
  protected readonly lastStory = computed(() => {
    const ended = this.endedExecution.hasValue() ? this.endedExecution.value() : null;
    return this.playableStory(ended?.reachedKeyPoints.at(-1)?.id ?? null);
  });

  protected readonly pending = signal(false);
  protected readonly positionError = signal<string | null>(null);
  protected readonly checkError = signal<string | null>(null);
  protected readonly abandonError = signal<string | null>(null);
  // A rejected confirmation of a detail, shown above the image of its key point.
  protected readonly findError = signal<{ keyPointId: string; message: string } | null>(null);
  // A rejected unlock, shown next to the "Otključaj" button of its chapter.
  protected readonly unlockError = signal<{ keyPointId: string; message: string } | null>(null);
  protected readonly unlocked = signal(false);

  protected readonly reasonLabels = reasonLabels;
  protected readonly hasSameContent = hasSameContent;
  protected readonly storyStateBadges = storyStateBadges;
  protected readonly storyStateLabels = storyStateLabels;

  // True while the section that confirms abandoning the tour is open.
  protected readonly confirmingAbandon = signal(false);

  // The place whose report waits for the tourist's confirmation. The question is shown only while
  // that place is still the next one.
  protected readonly confirmingClosedId = signal<string | null>(null);
  // A rejected report or answer to a warning, shown on the card with the next key point.
  protected readonly planError = signal<string | null>(null);

  // The plan before the last change and the places that caused it, until the tourist closes what
  // changed.
  protected readonly planBefore = signal<ActivePlanDto | null>(null);
  protected readonly closedPlaces = signal<ClosedPlace[]>([]);

  // How many key points were reached before the check that reached another one, until the tourist
  // closes its secret.
  private readonly reachedBefore = signal<number | null>(null);

  // The "next point" card covers the map's left side (26rem and its margin), so the view is
  // fitted to the right of it.
  protected readonly nextCardWidth = 26 * 16 + 16;

  protected readonly menuOpen = signal(false);
  protected readonly storyOpen = signal(false);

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
  // The last check, so a change of the plan can wait for it to end.
  private lastCheck: Promise<void> = Promise.resolve();

  protected readonly savedPosition = computed(() =>
    this.position.hasValue() ? this.position.value() : null,
  );

  // Reached points are green with a tick, the next one stands out, the rest wait in grey.
  protected readonly mapLocations = computed<MapLocation[]>(() => {
    const active = this.active();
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

  // The map fits its view again only when the plan changes or a key point is reached, not when
  // a warning appears while the tourist looks at another part of the map.
  protected readonly mapFitKey = computed(() => {
    const active = this.active();
    const placeIds = active?.keyPoints.map((keyPoint) => keyPoint.placeId) ?? [];
    return [active?.reachedKeyPointCount, ...placeIds].join();
  });

  protected readonly progress = computed(() => {
    const active = this.active();
    return active === null
      ? '0%'
      : formatProgress(active.reachedKeyPointCount, active.keyPoints.length);
  });

  // The next key point is the map's target, so the map draws the route from the position to it.
  protected readonly nextKeyPoint = computed(() => {
    const active = this.active();
    return active?.keyPoints.find((keyPoint) => keyPoint.id === active.nextKeyPointId) ?? null;
  });

  // The path that is left, in straight lines: from the saved position over the unreached places.
  protected readonly remainingKm = computed(() => {
    const active = this.active();
    const reached = new Set(active?.reachedKeyPoints.map((keyPoint) => keyPoint.id));
    const remaining = (active?.keyPoints ?? []).filter((keyPoint) => !reached.has(keyPoint.id));
    const position = this.savedPosition();
    return pathLengthKm([...(position === null ? [] : [{ ...position, name: '' }]), ...remaining]);
  });

  // The newly reached key point is the last one in the reloaded active tour, so the notice
  // waits until the reload brings one more than before.
  protected readonly reachedKeyPoint = computed(() => {
    const before = this.reachedBefore();
    const active = this.active();
    if (before === null || active === null || active.reachedKeyPoints.length <= before) {
      return null;
    }
    return active.reachedKeyPoints.at(-1) ?? null;
  });

  // The chapter of the newly reached key point, which tells whether a challenge locks its story.
  protected readonly reachedChapter = computed(() => {
    const reached = this.reachedKeyPoint();
    const active = this.active();
    return active?.keyPoints.find((keyPoint) => keyPoint.id === reached?.id) ?? null;
  });

  // The story of the tour: every key point in tour order, a reached one with its story, image
  // and details.
  protected readonly chapters = computed(() => {
    const active = this.active();
    if (active === null) {
      return [];
    }
    return active.keyPoints.map((keyPoint) => ({
      keyPoint,
      reached: active.reachedKeyPoints.find((reached) => reached.id === keyPoint.id) ?? null,
    }));
  });

  // Every 10 seconds the page sends the last saved position, so the tourist reaches a key point
  // without another click. It runs right away too, so it is declared after everything it reads.
  private readonly check = repeatEvery(10_000, () => this.checkSavedPosition());

  // Every 30 seconds the tour is read again, so the author's changes and other tourists' reports
  // appear by themselves. After a failed read the last tour stays, and the next one tries again.
  private readonly refresh = repeatEvery(30_000, () => {
    if (!this.pending() && !this.checking()) {
      this.readTourAgain();
    }
  });

  // The story of the newly reached key point, offered with its secret. While another story is in
  // the player it is not offered, so one player never switches stories in the middle of a playback.
  protected readonly reachedStory = computed(() =>
    this.playing() === null ? this.playableStory(this.reachedKeyPoint()?.id ?? null) : null,
  );

  protected closeReached(): void {
    this.reachedBefore.set(null);
  }

  // Opening a story also closes the secret over the map, so the map stays in view while it plays.
  protected listen(keyPointId: string): void {
    this.listenError.set(null);
    this.reachedBefore.set(null);
    this.playingKeyPointId.set(keyPointId);
  }

  protected closePlayer(): void {
    this.playingKeyPointId.set(null);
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

  // reload() does nothing while the repeated read is on its way, and that read may have started
  // before the command. Setting the value cancels it, so the page always gets the newest tour.
  private readTourAgain(): void {
    if (this.activeTour.hasValue()) {
      this.lastRead.set(this.activeTour.value());
      this.activeTour.set(this.activeTour.value());
    }
    this.activeTour.reload();
  }

  protected reload(): void {
    this.activeTour.reload();
    this.position.reload();
  }

  // A click on the map saves the position; the marker moves only once the resource reloads.
  protected async setPosition(coordinates: MapCoordinates): Promise<void> {
    const active = this.active();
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

  // The tourist confirms a detail of a reached key point; the reloaded tour shows its story.
  protected async findDetail(
    executionId: string,
    keyPointId: string,
    detail: ReachedKeyPointDetailDto,
  ): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.findError.set(null);
    try {
      await this.tourExecutions.findDetail(executionId, { keyPointId, detailId: detail.id });
      this.readTourAgain();
    } catch (failure) {
      this.findError.set({
        keyPointId,
        message: serverMessage(failure, 'Detalj nije moguće potvrditi.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  // The address of the challenge in the Games module, by its kind.
  protected challengeLink(challenge: KeyPointChallengeDto): string[] {
    return challenge.kind === 'Quiz'
      ? ['/games/quizzes', challenge.challengeId, 'map']
      : ['/games/location-challenges', challenge.challengeId, 'play'];
  }

  // The tourist asks to unlock a locked chapter; the reloaded tour shows its story. A rejection
  // also reloads the tour, since the chapter may already be unlocked or the session over.
  protected async unlockStory(executionId: string, keyPointId: string): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.unlockError.set(null);
    this.unlocked.set(false);
    try {
      await this.tourExecutions.unlockStory(executionId, { keyPointId });
      this.unlocked.set(true);
    } catch (failure) {
      this.unlockError.set({
        keyPointId,
        message: serverMessage(failure, 'Priču nije moguće otključati.'),
      });
    } finally {
      this.readTourAgain();
      this.pending.set(false);
    }
  }

  protected askToReport(placeId: string): void {
    this.planError.set(null);
    this.confirmingClosedId.set(placeId);
  }

  // The tourist stands before a closed place: it is left out and the rest is planned again.
  protected async reportClosed(active: ActiveTourDto, next: ActiveKeyPointDto): Promise<void> {
    await this.changePlan(
      active,
      [{ name: next.name, reason: 'ReportedClosed' }],
      () =>
        this.tourExecutions.reportClosed({
          placeId: next.placeId,
          moment: withOffset(localNow()),
        }),
      'Prijava nije poslata. Pokušajte ponovo.',
    );
    this.confirmingClosedId.set(null);
  }

  // The tourist agrees to all the shown warnings at once.
  protected async acceptPlanChange(active: ActiveTourDto): Promise<void> {
    await this.changePlan(
      active,
      active.warnings.map((warning) => ({ name: warning.placeName, reason: warning.reason })),
      () =>
        this.tourExecutions.acceptPlanChange({
          placeIds: warnedPlaceIds(active.warnings),
          moment: withOffset(localNow()),
        }),
      'Plan nije izmenjen. Pokušajte ponovo.',
    );
  }

  // The warnings go away with the reloaded tour, and the plan stays.
  protected async keepPlan(active: ActiveTourDto): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.planError.set(null);
    try {
      await this.lastCheck;
      await this.tourExecutions.keepPlan({
        placeIds: warnedPlaceIds(active.warnings),
        moment: withOffset(localNow()),
      });
    } catch (failure) {
      this.planError.set(serverMessage(failure, 'Izbor nije sačuvan. Pokušajte ponovo.'));
    } finally {
      this.readTourAgain();
      this.pending.set(false);
    }
  }

  // Runs a command that changes the plan, once a check already on its way has ended. The page then
  // follows the new plan, or shows the end of the tour when no place is left. A rejection also
  // reads the tour again, since the place may no longer be the next one.
  private async changePlan(
    active: ActiveTourDto,
    closedPlaces: ClosedPlace[],
    command: () => Promise<ReplanningResultDto>,
    fallback: string,
  ): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.planError.set(null);
    try {
      await this.lastCheck;
      if (this.endedExecutionId() !== null) {
        return;
      }
      const result = await command();
      if (result.status === 'InProgress') {
        this.planBefore.set(active.plan);
        this.closedPlaces.set(closedPlaces);
        this.readTourAgain();
        this.narrations.reload();
      } else {
        this.showEnd(active.executionId);
      }
    } catch (failure) {
      this.planError.set(serverMessage(failure, fallback));
      this.readTourAgain();
    } finally {
      this.pending.set(false);
    }
  }

  // The session is over, so nothing is checked or read again.
  private showEnd(executionId: string): void {
    this.check.stop();
    this.refresh.stop();
    this.endedExecutionId.set(executionId);
    this.narrations.reload();
  }

  // One tick of the timer: nothing is sent until the tour in progress and the position are known,
  // nor while a command is on its way, which could change the next key point.
  private async checkSavedPosition(): Promise<void> {
    const active = this.active();
    const position = this.savedPosition();
    if (active === null || position === null || this.pending()) {
      return;
    }
    await this.checkPosition(position, active.executionId);
  }

  private async checkPosition(coordinates: MapCoordinates, executionId: string): Promise<void> {
    if (this.checking()) {
      return;
    }
    this.lastCheck = this.sendCheck(coordinates, executionId);
    await this.lastCheck;
  }

  // Sends the coordinates; the server decides whether the next key point is reached.
  private async sendCheck(coordinates: MapCoordinates, executionId: string): Promise<void> {
    this.checking.set(true);
    const reachedBefore = this.activeTour.hasValue()
      ? (this.activeTour.value()?.reachedKeyPoints.length ?? 0)
      : 0;
    try {
      const result = await this.tourExecutions.checkPosition({
        latitude: coordinates.latitude,
        longitude: coordinates.longitude,
      });
      this.checkError.set(null);
      if (result.outcome === 'ReachedKeyPoint') {
        this.reachedBefore.set(reachedBefore);
        this.planError.set(null);
        this.readTourAgain();
        this.narrations.reload();
      } else if (result.outcome === 'CompletedTour') {
        this.showEnd(executionId);
      }
    } catch (failure) {
      this.checkError.set(serverMessage(failure, 'Provera pozicije nije uspela.'));
    } finally {
      this.checking.set(false);
    }
  }
}

function hasSameContent(a: unknown, b: unknown): boolean {
  return JSON.stringify(a) === JSON.stringify(b);
}

// One place can have two warnings, the author's change and a tourist's report.
function warnedPlaceIds(warnings: PlanWarningDto[]): string[] {
  return [...new Set(warnings.map((warning) => warning.placeId))];
}
