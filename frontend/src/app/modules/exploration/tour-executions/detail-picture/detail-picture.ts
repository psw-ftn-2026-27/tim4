import { Component, computed, input, output, signal } from '@angular/core';
import { formatProgress } from '../../../../shared/util/format';
import { ReachedKeyPointDetailDto } from '../../api/exploration-api-types';

// The image of a reached key point with an arrow, a number and a name for each of its details.
// Choosing a detail dims the rest of the image and shows the framed part enlarged; the tourist
// then confirms that they found it, and the page sends the command. A found detail shows its
// story, which the server sends only once the detail is found.
@Component({
  selector: 'app-detail-picture',
  styleUrl: './detail-picture.scss',
  templateUrl: './detail-picture.html',
})
export class DetailPicture {
  readonly imageAddress = input.required<string>();
  // In the order of the key point: a detail's number is its place in the list, starting from 1.
  readonly details = input.required<ReachedKeyPointDetailDto[]>();
  // True while the page is sending a confirmation, so the button cannot be pressed twice.
  readonly pending = input(false);

  readonly found = output<ReachedKeyPointDetailDto>();

  // Only the ID is kept, so after the page reloads its data the chosen detail shows its new state.
  protected readonly selectedId = signal<string | null>(null);

  protected readonly selected = computed(
    () => this.details().find((detail) => detail.id === this.selectedId()) ?? null,
  );

  protected readonly selectedNumber = computed(
    () => this.details().findIndex((detail) => detail.id === this.selectedId()) + 1,
  );

  protected readonly foundCount = computed(
    () => this.details().filter((detail) => detail.isFound).length,
  );

  protected readonly progress = computed(() =>
    formatProgress(this.foundCount(), this.details().length),
  );

  // The image's width divided by its height, known once the image has loaded; the enlarged part
  // needs it to keep the frame's proportions.
  private readonly imageRatio = signal<number | null>(null);

  // The framed part enlarged: the whole image is the background of a box with the frame's
  // proportions, scaled so that the frame fills the box and moved so that the frame is in it.
  protected readonly zoom = computed(() => {
    const detail = this.selected();
    const ratio = this.imageRatio();
    if (detail === null || ratio === null) {
      return null;
    }
    return {
      ratio: (detail.width * ratio) / detail.height,
      size: `${10000 / detail.width}% ${10000 / detail.height}%`,
      position: `${offset(detail.left, detail.width)}% ${offset(detail.top, detail.height)}%`,
    };
  });

  protected select(detail: ReachedKeyPointDetailDto): void {
    this.selectedId.set(this.selectedId() === detail.id ? null : detail.id);
  }

  protected measure(event: Event): void {
    const image = event.target as HTMLImageElement;
    if (image.naturalHeight > 0) {
      this.imageRatio.set(image.naturalWidth / image.naturalHeight);
    }
  }
}

// The background position, in percent, that puts a frame starting at `start` percent and
// `length` percent long at the start of the box. A frame as long as the image needs no move.
function offset(start: number, length: number): number {
  return length >= 100 ? 0 : (start / (100 - length)) * 100;
}
