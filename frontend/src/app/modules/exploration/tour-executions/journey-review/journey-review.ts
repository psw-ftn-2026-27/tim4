import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map';
import { formatDateTime, formatKm, formatMinutes } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ReachedKeyPointDetailDto,
  TourExecutionDto,
  TourExecutionStatus,
} from '../../api/exploration-api-types';
import { DetailPicture } from '../detail-picture/detail-picture';
import { TourExecutions } from '../tour-executions';

export const executionStatusBadges: Record<TourExecutionStatus, string> = {
  InProgress: 'badge badge--published',
  Completed: 'badge badge--success',
  Abandoned: 'badge badge--muted',
};

export const executionStatusLabels: Record<TourExecutionStatus, string> = {
  InProgress: '▶ U toku',
  Completed: '✓ Završena',
  Abandoned: '⊘ Napuštena',
};

// One of the tourist's sessions, opened from "Moja putovanja": every key point of the tour, reached
// or missed, beside the map of the planned path and the map of the walked one. A reached key point has its image and details, where
// the tourist confirms the details still left to find.
@Component({
  imports: [DetailPicture, LocationMap, RouterLink],
  selector: 'app-journey-review',
  styleUrl: './journey-review.scss',
  templateUrl: './journey-review.html',
})
export class JourneyReview {
  private readonly tourExecutions = inject(TourExecutions);

  // The session ID from the route journeys/:executionId.
  readonly executionId = input.required<string>();

  protected readonly execution = httpResource<TourExecutionDto>(
    () => `/api/exploration/tour-executions/${this.executionId()}`,
  );

  // Every key point in tour order: when it was reached, and what the server reveals for a reached one.
  protected readonly keyPoints = computed(() => {
    const execution = this.execution.hasValue() ? this.execution.value() : null;
    if (execution === null) {
      return [];
    }
    return execution.plannedKeyPoints.map((planned) => ({
      planned,
      reached: execution.reachedKeyPoints.find((reached) => reached.id === planned.id) ?? null,
    }));
  });

  // A reached key point is green with a tick, a missed one is grey.
  protected readonly pins = computed<MapLocation[]>(() =>
    this.keyPoints().map(({ planned }, index) => ({
      latitude: planned.latitude,
      longitude: planned.longitude,
      name: planned.name,
      label: planned.reachedAt === null ? String(index + 1) : `✓ ${index + 1}`,
      tone: planned.reachedAt === null ? 'muted' : 'owned',
    })),
  );

  // Where the tourist really walked: the same key points, so both maps share their order, and then a
  // dot for every recorded position. Checks repeat while the tourist stands still, so a position
  // equal to the one before it is left out.
  protected readonly walkedPins = computed<MapLocation[]>(() => {
    const path = this.execution.hasValue() ? this.execution.value().walkedPath.flat() : [];
    const positions = path.filter(
      (position, index) =>
        index === 0 ||
        position.latitude !== path[index - 1].latitude ||
        position.longitude !== path[index - 1].longitude,
    );
    const dots = positions.map((position, index): MapLocation => ({
      latitude: position.latitude,
      longitude: position.longitude,
      name: `Vaša pozicija ${index + 1} od ${positions.length}`,
      tone: 'next',
    }));
    return [...this.pins(), ...dots];
  });

  // While the tour is in progress the tourist can still reach the rest, so nothing is missed yet.
  protected readonly unreachedLabel = computed(() =>
    this.execution.hasValue() && this.execution.value().status === 'InProgress'
      ? 'Još nije dostignuta'
      : 'Propuštena',
  );

  // The key point whose card or pin is under the mouse.
  protected readonly hoveredIndex = signal<number | null>(null);

  // On the map of the walked path the pins after the key points are positions, which have no card.
  protected hoverWalkedPin(index: number | null): void {
    this.hoveredIndex.set(index !== null && index < this.keyPoints().length ? index : null);
  }

  protected readonly pending = signal(false);
  // A rejected confirmation of a detail, shown above the image of its key point.
  protected readonly findError = signal<{ keyPointId: string; message: string } | null>(null);

  protected readonly statusBadges = executionStatusBadges;
  protected readonly statusLabels = executionStatusLabels;

  protected readonly formatDateTime = formatDateTime;
  protected readonly formatKm = formatKm;
  protected readonly formatMinutes = formatMinutes;

  // The tourist confirms a detail of a reached key point; the reloaded session shows its story.
  protected async findDetail(keyPointId: string, detail: ReachedKeyPointDetailDto): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.findError.set(null);
    try {
      await this.tourExecutions.findDetail(this.executionId(), { keyPointId, detailId: detail.id });
      this.execution.reload();
    } catch (failure) {
      this.findError.set({
        keyPointId,
        message: serverMessage(failure, 'Detalj nije moguće potvrditi.'),
      });
    } finally {
      this.pending.set(false);
    }
  }
}
