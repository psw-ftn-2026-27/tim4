import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, maxLength, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { AudioPlayer } from '../../../../shared/audio/audio-player';
import { AudioRecorder } from '../../../../shared/audio/audio-recorder';
import { AudioWaveform } from '../../../../shared/audio/audio-waveform';
import { decodePeaks } from '../../../../shared/audio/decode-peaks';
import { formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import { KeyPointNarrationDto, KeyPointWithDetailsDto } from '../../api/exploration-api-types';
import { TourAuthoring } from '../tour-authoring';

// The same limits the server checks; the server repeats every check.
const MAX_TAKES = 5;
const MAX_SECONDS = 120;
// The recorder stops by a timer, and the decoded sound can come out a fraction of a second longer,
// so it stops a second early and a full-length recording still fits the server's limit.
const RECORDER_SECONDS = MAX_SECONDS - 1;
const MAX_TRANSCRIPT_LENGTH = 2000;
// How many bars the waveform has.
const PEAK_COUNT = 160;

// A recording made in this page, waiting to be saved.
interface Recording {
  blob: Blob;
  src: string;
  peaks: number[];
  duration: number;
}

// The author records a version of a key point's story with the microphone, listens to it with its
// waveform and saves it with its text. Saving goes back to the key point's story.
@Component({
  imports: [AudioPlayer, AudioRecorder, AudioWaveform, FormField, RouterLink],
  selector: 'app-narration-studio',
  styleUrl: './narration-studio.scss',
  templateUrl: './narration-studio.html',
})
export class NarrationStudio {
  private readonly tourAuthoring = inject(TourAuthoring);
  private readonly router = inject(Router);

  // The tour ID and the key point ID from the route mine/:id/key-points/:keyPointId/narration/studio.
  readonly id = input.required<string>();
  readonly keyPointId = input.required<string>();

  protected readonly keyPoint = httpResource<KeyPointWithDetailsDto>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points/${this.keyPointId()}/details`,
  );
  protected readonly narrations = httpResource<KeyPointNarrationDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/narrations`,
  );

  protected readonly isDraft = computed(() => this.keyPoint.value()?.tourStatus === 'Draft');
  protected readonly isFull = computed(() => {
    const story = this.narrations.value()?.find((each) => each.keyPointId === this.keyPointId());
    return (story?.takes.length ?? 0) >= MAX_TAKES;
  });

  protected readonly recorderSeconds = RECORDER_SECONDS;
  protected readonly maxTakes = MAX_TAKES;

  protected readonly recording = signal(false);
  protected readonly last = signal<Recording | null>(null);
  protected readonly recorderError = signal<string | null>(null);

  // The player's position, drawn on the waveform, and the second the author clicked on it.
  protected readonly progress = signal<number | null>(null);
  protected readonly seekTo = signal<number | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = form(signal({ transcript: '' }), (path) => {
    required(path.transcript, { message: 'Tekst priče je obavezan.' });
    maxLength(path.transcript, MAX_TRANSCRIPT_LENGTH, {
      message: `Tekst priče može imati najviše ${MAX_TRANSCRIPT_LENGTH} znakova.`,
    });
  });

  protected seconds(value: number): string {
    return `${formatNumber(value)} s`;
  }

  protected onRecordingChange(recording: boolean): void {
    this.recording.set(recording);
    if (recording) {
      this.recorderError.set(null);
      this.error.set(null);
    }
  }

  // A new recording replaces the previous one; its length comes from decoding the sound itself.
  protected async useRecording(blob: Blob): Promise<void> {
    try {
      const decoded = await decodePeaks(blob, PEAK_COUNT);
      if (decoded.duration > MAX_SECONDS) {
        this.recorderError.set('Snimak traje duže od 2 minuta. Snimite kraći.');
        return;
      }
      this.discard();
      this.last.set({
        blob,
        src: URL.createObjectURL(blob),
        peaks: decoded.peaks,
        duration: decoded.duration,
      });
    } catch {
      this.recorderError.set('Snimak nije moguće pročitati. Snimite ponovo.');
    }
  }

  protected discard(): void {
    const previous = this.last();
    if (previous !== null) {
      // The old address would keep its sound in memory until the tab is closed.
      URL.revokeObjectURL(previous.src);
    }
    this.last.set(null);
    this.progress.set(null);
    this.seekTo.set(null);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form().markAsTouched();
      return;
    }
    const recorded = this.last();
    if (recorded === null) {
      this.error.set('Prvo snimite priču.');
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      // The server names the file by its content, so this name only labels the upload.
      const file = new File([recorded.blob], 'snimak', { type: recorded.blob.type });
      await this.tourAuthoring.addNarrationTake(
        this.id(),
        this.keyPointId(),
        {
          isRecorded: true,
          durationInSeconds: recorded.duration,
          transcript: this.form.transcript().value(),
        },
        file,
      );
      this.discard();
      await this.router.navigate([
        '/exploration/mine',
        this.id(),
        'key-points',
        this.keyPointId(),
        'narration',
      ]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Snimak nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
    }
  }
}
