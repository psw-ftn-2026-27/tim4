import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { KeyPointDetailDto, KeyPointWithDetailsDto } from '../../api/exploration-api-types';
import { TourAuthoring } from '../tour-authoring';

// A frame on the image, in percent of its width (left, width) and height (top, height).
interface Frame {
  left: number;
  top: number;
  width: number;
  height: number;
}

const MAX_DETAILS = 5;
const EMPTY_DETAIL = { name: '', story: '' };

// The author marks the details on a key point's image: drags a frame over the image, then
// names the detail and tells its story. A detail's number is its place in the list.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-detail-marking',
  styleUrl: './detail-marking.scss',
  templateUrl: './detail-marking.html',
})
export class DetailMarking {
  private readonly tourAuthoring = inject(TourAuthoring);

  // The tour ID and the key point ID from the route mine/:id/key-points/:keyPointId/details.
  readonly id = input.required<string>();
  readonly keyPointId = input.required<string>();

  protected readonly keyPoint = httpResource<KeyPointWithDetailsDto>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points/${this.keyPointId()}/details`,
  );

  protected readonly details = computed(() => this.keyPoint.value()?.details ?? []);
  protected readonly isDraft = computed(() => this.keyPoint.value()?.tourStatus === 'Draft');
  protected readonly isFull = computed(() => this.details().length >= MAX_DETAILS);

  // The form is open while adding (no edited detail) or editing (the edited detail).
  protected readonly formOpen = signal(false);
  protected readonly editedDetail = signal<KeyPointDetailDto | null>(null);
  // The detail waiting for the author to confirm its removal.
  protected readonly removedDetail = signal<KeyPointDetailDto | null>(null);

  // The frame of the detail being added or edited, and the point where a drag started.
  protected readonly frame = signal<Frame | null>(null);
  private readonly dragStart = signal<{ x: number; y: number } | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly form = form(signal({ ...EMPTY_DETAIL }), (path) => {
    required(path.name, { message: 'Naziv je obavezan.' });
    required(path.story, { message: 'Priča je obavezna.' });
  });

  // A new frame is drawn only on a draft tour, and only while the point has room for a new
  // detail or the form is open (then the new frame replaces the one in the form).
  protected readonly canDraw = computed(
    () =>
      this.isDraft() &&
      !this.pending() &&
      this.removedDetail() === null &&
      (this.formOpen() || !this.isFull()),
  );

  // What the image shows: every stored frame with its number, except the edited one, which is
  // shown where the author has just put it.
  protected readonly shownFrames = computed(() => {
    const edited = this.editedDetail();
    const current = this.frame();
    const frames: { number: number; frame: Frame; current: boolean }[] = [];
    this.details().forEach((detail, index) => {
      if (detail.id !== edited?.id) {
        frames.push({ number: index + 1, frame: detail, current: false });
      } else if (current !== null) {
        frames.push({ number: index + 1, frame: current, current: true });
      }
    });
    if (edited === null && current !== null) {
      frames.push({ number: this.details().length + 1, frame: current, current: true });
    }
    return frames;
  });

  protected startDrawing(event: PointerEvent): void {
    if (!this.canDraw()) {
      return;
    }
    // The image area is the element the handler is on; it keeps the pointer until it is let go.
    const area = event.currentTarget as HTMLElement;
    area.setPointerCapture(event.pointerId);
    const point = pointIn(area, event);
    this.dragStart.set(point);
  }

  protected continueDrawing(event: PointerEvent): void {
    const start = this.dragStart();
    if (start === null) {
      return;
    }
    const point = pointIn(event.currentTarget as HTMLElement, event);
    const frame = frameBetween(start, point);
    if (frame.width > 0 && frame.height > 0) {
      if (!this.formOpen()) {
        this.openForm(null, { ...EMPTY_DETAIL });
      }
      this.frame.set(frame);
    }
  }

  protected stopDrawing(): void {
    this.dragStart.set(null);
  }

  protected startEdit(detail: KeyPointDetailDto): void {
    this.openForm(detail, { name: detail.name, story: detail.story });
    this.frame.set({
      left: detail.left,
      top: detail.top,
      width: detail.width,
      height: detail.height,
    });
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.editedDetail.set(null);
    this.frame.set(null);
    this.form().reset({ ...EMPTY_DETAIL });
  }

  protected startRemove(detail: KeyPointDetailDto): void {
    this.error.set(null);
    this.notice.set(null);
    this.removedDetail.set(detail);
  }

  protected cancelRemove(): void {
    this.removedDetail.set(null);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form().markAsTouched();
      return;
    }
    const frame = this.frame();
    if (frame === null) {
      return;
    }
    const edited = this.editedDetail();
    const dto = {
      name: this.form.name().value(),
      story: this.form.story().value(),
      ...frame,
    };
    this.pending.set(true);
    this.error.set(null);
    try {
      if (edited === null) {
        await this.tourAuthoring.addKeyPointDetail(this.id(), this.keyPointId(), dto);
      } else {
        await this.tourAuthoring.changeKeyPointDetail(this.id(), this.keyPointId(), edited.id, dto);
      }
      this.notice.set(edited === null ? 'Detalj je dodat.' : 'Detalj je sačuvan.');
      this.keyPoint.reload();
      this.closeForm();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Detalj nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async confirmRemove(): Promise<void> {
    const removed = this.removedDetail();
    if (removed === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourAuthoring.removeKeyPointDetail(this.id(), this.keyPointId(), removed.id);
      this.notice.set(`Detalj „${removed.name}“ je uklonjen.`);
      this.keyPoint.reload();
      this.removedDetail.set(null);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Detalj nije moguće ukloniti.'));
    } finally {
      this.pending.set(false);
    }
  }

  private openForm(detail: KeyPointDetailDto | null, values: typeof EMPTY_DETAIL): void {
    this.error.set(null);
    this.notice.set(null);
    this.editedDetail.set(detail);
    this.form().reset(values);
    this.formOpen.set(true);
  }
}

// The pointer's place in percent of the area's width and height, kept inside the area.
function pointIn(area: HTMLElement, event: PointerEvent): { x: number; y: number } {
  const box = area.getBoundingClientRect();
  return {
    x: percent(event.clientX - box.left, box.width),
    y: percent(event.clientY - box.top, box.height),
  };
}

function percent(part: number, whole: number): number {
  const value = (part / whole) * 100;
  return Math.round(Math.min(100, Math.max(0, value)) * 10) / 10;
}

// The frame between two corners, whichever way the author dragged.
function frameBetween(a: { x: number; y: number }, b: { x: number; y: number }): Frame {
  const left = Math.min(a.x, b.x);
  const top = Math.min(a.y, b.y);
  return {
    left,
    top,
    width: Math.round((Math.max(a.x, b.x) - left) * 10) / 10,
    height: Math.round((Math.max(a.y, b.y) - top) * 10) / 10,
  };
}
