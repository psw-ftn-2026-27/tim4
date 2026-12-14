import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, max, maxLength, min, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { AudioPlayer } from '../../../../shared/audio/audio-player';
import { formatDate, formatNumber } from '../../../../shared/util/format';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  KeyPointNarrationDto,
  KeyPointWithDetailsDto,
  NarrationSource,
  NarrationTakeDto,
} from '../../api/exploration-api-types';
import {
  MAX_SPEED,
  MIN_SPEED,
  NarrationGeneration,
  NarrationGenerationValue,
  SpeechVoiceCode,
  VOICE_LABELS,
} from '../narration-generation/narration-generation';
import { takeRange } from '../narration-trim/narration-trim';
import { TourAuthoring } from '../tour-authoring';

// The same limits the server checks; the server repeats every check.
const MAX_TAKES = 5;
const MAX_SIZE = 5 * 1024 * 1024;
const MAX_DURATION_IN_SECONDS = 120;
const MAX_TRANSCRIPT_LENGTH = 2000;
const ALLOWED_TYPES = [
  'audio/webm',
  'audio/ogg',
  'audio/mpeg',
  'audio/mp3',
  'audio/wav',
  'audio/x-wav',
  'audio/wave',
  'audio/mp4',
  'audio/x-m4a',
];

export const SOURCE_LABELS: Record<NarrationSource, string> = {
  Recorded: 'Snimljena u studiju',
  Uploaded: 'Otpremljen fajl',
  Generated: 'Generisana iz teksta',
};

// The author keeps up to five versions of a key point's spoken story, each with its text, and
// chooses the one tourists hear. Versions change only while the tour is a draft.
@Component({
  imports: [AudioPlayer, FormField, NarrationGeneration, RouterLink],
  selector: 'app-narration-takes',
  styleUrl: './narration-takes.scss',
  templateUrl: './narration-takes.html',
})
export class NarrationTakes {
  private readonly tourAuthoring = inject(TourAuthoring);

  // The tour ID and the key point ID from the route mine/:id/key-points/:keyPointId/narration.
  readonly id = input.required<string>();
  readonly keyPointId = input.required<string>();

  // The key point's name and the tour's status come with its details.
  protected readonly keyPoint = httpResource<KeyPointWithDetailsDto>(
    () => `/api/exploration/tours/mine/${this.id()}/key-points/${this.keyPointId()}/details`,
  );
  // The server returns the stories of every key point of the tour that has one.
  protected readonly narrations = httpResource<KeyPointNarrationDto[]>(
    () => `/api/exploration/tours/mine/${this.id()}/narrations`,
  );

  protected readonly narration = computed(
    () => this.narrations.value()?.find((story) => story.keyPointId === this.keyPointId()) ?? null,
  );
  protected readonly takes = computed(() => this.narration()?.takes ?? []);
  protected readonly isDraft = computed(() => this.keyPoint.value()?.tourStatus === 'Draft');
  protected readonly isFull = computed(() => this.takes().length >= MAX_TAKES);
  protected readonly hasNoActive = computed(
    () => this.takes().length > 0 && this.narration()?.activeTakeId === null,
  );

  protected readonly sourceLabels = SOURCE_LABELS;
  protected readonly range = takeRange;
  protected readonly maxTakes = MAX_TAKES;

  // The chosen file, its preview and its length, read by the preview player.
  protected readonly file = signal<File | null>(null);
  protected readonly preview = signal<string | null>(null);
  protected readonly duration = signal<number | null>(null);
  protected readonly fileError = signal<string | null>(null);

  // The take waiting for the author to confirm its removal.
  protected readonly removedTake = signal<NarrationTakeDto | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly form = form(signal({ transcript: '' }), (path) => {
    required(path.transcript, { message: 'Tekst priče je obavezan.' });
    maxLength(path.transcript, MAX_TRANSCRIPT_LENGTH, {
      message: `Tekst priče može imati najviše ${MAX_TRANSCRIPT_LENGTH} znakova.`,
    });
  });

  protected readonly generationPending = signal(false);
  protected readonly generationError = signal<string | null>(null);

  protected readonly generationForm = form(
    signal<NarrationGenerationValue>(emptyGeneration()),
    (path) => {
      required(path.transcript, { message: 'Tekst priče je obavezan.' });
      maxLength(path.transcript, MAX_TRANSCRIPT_LENGTH, {
        message: `Tekst priče može imati najviše ${MAX_TRANSCRIPT_LENGTH} znakova.`,
      });
      required(path.speed, { message: 'Unesite brzinu govora.' });
      min(path.speed, MIN_SPEED, {
        message: `Brzina mora biti najmanje ${formatNumber(MIN_SPEED)}.`,
      });
      max(path.speed, MAX_SPEED, {
        message: `Brzina može biti najviše ${formatNumber(MAX_SPEED)}.`,
      });
    },
  );

  protected audioAddress(take: NarrationTakeDto): string {
    return `/api/exploration/narration-audio/${take.audioFileName}`;
  }

  // A generated take shows the voice and speed it was spoken with.
  protected voice(take: NarrationTakeDto): string | null {
    if (take.voice === null || take.speed === null) {
      return null;
    }
    const name = VOICE_LABELS[take.voice as SpeechVoiceCode] ?? take.voice;
    return `${name}, brzina ${formatNumber(take.speed)}`;
  }

  protected seconds(value: number): string {
    return `${formatNumber(value)} s`;
  }

  protected date(iso: string): string {
    return formatDate(iso);
  }

  protected onFileChange(event: Event): void {
    const field = event.target as HTMLInputElement;
    const chosen = field.files?.[0];
    // Clear the field so choosing the same file again still raises a change.
    field.value = '';
    if (!chosen) {
      return;
    }

    this.duration.set(null);
    this.preview.set(null);
    const reason = rejectionReason(chosen);
    if (reason) {
      this.file.set(null);
      this.fileError.set(reason);
      return;
    }
    this.file.set(chosen);
    this.fileError.set(null);

    // A data URL lives only in this page, so there is nothing to release afterwards.
    const reader = new FileReader();
    reader.onload = () => {
      // Ignore a late result when another file was chosen in the meantime.
      if (this.file() === chosen) {
        this.preview.set(reader.result as string);
      }
    };
    reader.readAsDataURL(chosen);
  }

  // The preview player reads the file's length; the server needs it with the file.
  protected onPreviewLoaded(event: Event): void {
    const length = (event.target as HTMLAudioElement).duration;
    if (!Number.isFinite(length) || length <= 0) {
      this.fileError.set('Trajanje zapisa nije moguće pročitati. Izaberite drugi fajl.');
      return;
    }
    if (length > MAX_DURATION_IN_SECONDS) {
      this.fileError.set('Zapis traje duže od 2 minuta.');
      return;
    }
    this.duration.set(length);
  }

  protected removeFile(): void {
    this.file.set(null);
    this.preview.set(null);
    this.duration.set(null);
    this.fileError.set(null);
  }

  protected async add(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form().markAsTouched();
      return;
    }
    const file = this.file();
    const duration = this.duration();
    if (file === null || duration === null) {
      this.fileError.set(this.fileError() ?? 'Izaberite zvučni zapis.');
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await this.tourAuthoring.addNarrationTake(
        this.id(),
        this.keyPointId(),
        { isRecorded: false, durationInSeconds: duration, transcript: this.form.transcript().value() },
        file,
      );
      this.notice.set('Verzija priče je dodata.');
      this.form().reset({ transcript: '' });
      this.removeFile();
      this.narrations.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Verziju priče nije moguće dodati.'));
    } finally {
      this.pending.set(false);
    }
  }

  // Speaking the text takes a moment on the server, so only this form waits; the other one stays usable.
  protected async generate(): Promise<void> {
    const value = this.generationForm().value();
    this.generationPending.set(true);
    this.generationError.set(null);
    this.notice.set(null);
    try {
      await this.tourAuthoring.generateNarrationTake(this.id(), this.keyPointId(), {
        transcript: value.transcript,
        voice: value.voice,
        speed: value.speed ?? 1,
      });
      this.notice.set('Verzija priče je generisana.');
      this.generationForm().reset(emptyGeneration());
      this.narrations.reload();
    } catch (failure) {
      this.generationError.set(serverMessage(failure, 'Verziju priče nije moguće generisati.'));
    } finally {
      this.generationPending.set(false);
    }
  }

  protected async choose(take: NarrationTakeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await this.tourAuthoring.chooseActiveNarrationTake(this.id(), this.keyPointId(), take.id);
      this.notice.set('Turisti će čuti izabranu verziju.');
      this.narrations.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Verziju nije moguće izabrati.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected startRemove(take: NarrationTakeDto): void {
    this.error.set(null);
    this.notice.set(null);
    this.removedTake.set(take);
  }

  protected cancelRemove(): void {
    this.removedTake.set(null);
  }

  protected async confirmRemove(): Promise<void> {
    const removed = this.removedTake();
    if (removed === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourAuthoring.removeNarrationTake(this.id(), this.keyPointId(), removed.id);
      this.notice.set('Verzija priče je uklonjena.');
      this.removedTake.set(null);
      this.narrations.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Verziju priče nije moguće ukloniti.'));
    } finally {
      this.pending.set(false);
    }
  }
}

function emptyGeneration(): NarrationGenerationValue {
  return { transcript: '', voice: 'sr-zenski', speed: 1 };
}

function rejectionReason(chosen: File): string | null {
  if (!ALLOWED_TYPES.includes(chosen.type)) {
    return `${chosen.name} nije podržan format. Dozvoljeni su WebM, Ogg, MP3, WAV i M4A.`;
  }
  if (chosen.size > MAX_SIZE) {
    return 'Zvučni zapis je veći od 5 MB.';
  }
  return null;
}
