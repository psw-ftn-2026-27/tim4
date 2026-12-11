import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AudioPlayer, AudioRange } from '../../../../shared/audio/audio-player';
import { AudioWaveform } from '../../../../shared/audio/audio-waveform';
import { decodePeaks } from '../../../../shared/audio/decode-peaks';
import { formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  KeyPointNarrationDto,
  KeyPointWithDetailsDto,
  NarrationTakeDto,
} from '../../api/exploration-api-types';
import { DecodedSound } from '../take-preview/take-preview';
import { TourAuthoring } from '../tour-authoring';

// How many bars the waveform has.
const PEAK_COUNT = 160;
// The same limit the server checks; the server repeats the check.
const MIN_TRIMMED_SECONDS = 1;

// The part of a stored take tourists hear, or null when they hear the whole recording.
export function takeRange(take: NarrationTakeDto): AudioRange | null {
  return take.trimStartInSeconds === null || take.trimEndInSeconds === null
    ? null
    : { start: take.trimStartInSeconds, end: take.trimEndInSeconds };
}

// The author marks where a version of a key point's story starts and ends, from the player's
// position, so tourists hear only that part. The recording itself is never cut.
@Component({
  imports: [AudioPlayer, AudioWaveform, RouterLink],
  selector: 'app-narration-trim',
  styleUrl: './narration-trim.scss',
  templateUrl: './narration-trim.html',
})
export class NarrationTrim {
  private readonly tourAuthoring = inject(TourAuthoring);

  // The IDs from the route mine/:id/key-points/:keyPointId/narration/takes/:takeId/trim.
  readonly id = input.required<string>();
  readonly keyPointId = input.required<string>();
  readonly takeId = input.required<string>();

  protected readonly keyPoint = httpResource<KeyPointWithDetailsDto>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points/${this.keyPointId()}/details`,
  );
  protected readonly narrations = httpResource<KeyPointNarrationDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/narrations`,
  );

  protected readonly takes = computed(
    () =>
      this.narrations.value()?.find((story) => story.keyPointId === this.keyPointId())?.takes ?? [],
  );
  protected readonly number = computed(
    () => this.takes().findIndex((take) => take.id === this.takeId()) + 1,
  );
  protected readonly take = computed(() => this.takes()[this.number() - 1] ?? null);
  protected readonly isDraft = computed(() => this.keyPoint.value()?.tourStatus === 'Draft');

  protected readonly sound = signal<DecodedSound | null>(null);
  protected readonly soundFailed = signal(false);
  protected readonly progress = signal<number | null>(null);
  protected readonly seekTo = signal<number | null>(null);

  // The author's marks: undefined until they change something, null for the whole recording.
  private readonly edited = signal<AudioRange | null | undefined>(undefined);

  protected readonly saved = computed(() => {
    const take = this.take();
    return take === null ? null : takeRange(take);
  });
  protected readonly range = computed(() => {
    const edited = this.edited();
    return edited === undefined ? this.saved() : edited;
  });
  protected readonly isValid = computed(() => {
    const range = this.range();
    return range === null || range.end - range.start >= MIN_TRIMMED_SECONDS;
  });
  protected readonly isChanged = computed(() => {
    const range = this.range();
    const saved = this.saved();
    return range?.start !== saved?.start || range?.end !== saved?.end;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  constructor() {
    // The sound is read by the browser's AudioContext, outside the component tree, and only once
    // the take's address has arrived, so an effect starts it rather than a computed.
    effect(() => {
      const take = this.take();
      if (take !== null && this.sound() === null && !this.soundFailed()) {
        void this.readSound(take);
      }
    });
  }

  protected audioAddress(take: NarrationTakeDto): string {
    return `/api/exploration/narration-audio/${take.audioFileName}`;
  }

  protected seconds(value: number): string {
    return `${formatNumber(value)} s`;
  }

  protected markStart(): void {
    const length = this.take()?.durationInSeconds ?? 0;
    this.edited.set({ start: this.position(), end: this.range()?.end ?? length });
    this.notice.set(null);
  }

  protected markEnd(): void {
    this.edited.set({ start: this.range()?.start ?? 0, end: this.position() });
    this.notice.set(null);
  }

  protected playWhole(): void {
    this.edited.set(null);
    this.notice.set(null);
  }

  protected async save(): Promise<void> {
    const take = this.take();
    if (take === null || !this.isValid() || !this.isChanged()) {
      return;
    }
    const range = this.range();
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      if (range === null) {
        await this.tourAuthoring.removeNarrationTakeTrim(this.id(), this.keyPointId(), take.id);
        this.notice.set('Verzija se ponovo pušta cela.');
      } else {
        await this.tourAuthoring.trimNarrationTake(this.id(), this.keyPointId(), take.id, {
          startInSeconds: range.start,
          endInSeconds: range.end,
        });
        this.notice.set('Skraćivanje je sačuvano.');
      }
      this.edited.set(undefined);
      this.narrations.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Skraćivanje nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
    }
  }

  // The player's position, rounded to a tenth of a second and kept within the stored length,
  // which the browser may read slightly longer than the server measured it.
  private position(): number {
    const length = this.take()?.durationInSeconds ?? 0;
    const second = Math.round((this.progress() ?? 0) * 10) / 10;
    return Math.min(Math.max(second, 0), length);
  }

  private async readSound(take: NarrationTakeDto): Promise<void> {
    try {
      this.sound.set(await decodePeaks(this.audioAddress(take), PEAK_COUNT));
    } catch {
      this.soundFailed.set(true);
    }
  }
}
