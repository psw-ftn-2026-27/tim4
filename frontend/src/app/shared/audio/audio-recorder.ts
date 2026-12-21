import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { peaks } from './peaks';

// The messages the page shows when recording cannot start, by the name of the browser's error.
const DENIED =
  'Pristup mikrofonu nije dozvoljen. Dozvolite ga u podešavanjima pregledača i pokušajte ponovo.';
const MISSING = 'Mikrofon nije pronađen. Priključite mikrofon i pokušajte ponovo.';
const FAILED = 'Snimanje nije moguće pokrenuti. Pokušajte ponovo.';
const UNSUPPORTED =
  'Ovaj pregledač ne podržava snimanje zvuka. Otvorite stranicu u Chrome-u ili Firefox-u.';

// The exception to the Angular subset (see README.md): DestroyRef turns the microphone and the
// AudioContext off when the page is left in the middle of a recording, so the browser's
// microphone icon never stays on. The recording itself uses the browser's getUserMedia,
// MediaRecorder and AnalyserNode. Pages use only the inputs and the outputs.
@Component({
  selector: 'app-audio-recorder',
  styleUrl: './audio-recorder.scss',
  templateUrl: './audio-recorder.html',
})
export class AudioRecorder {
  // After this many seconds the recording stops by itself, as if "Zaustavi" was pressed.
  readonly maxSeconds = input<number | null>(null);

  // The finished recording, sent after it stops.
  readonly recorded = output<Blob>();
  // True when a recording starts and false when it stops, so the page can lock its other actions.
  readonly recordingChange = output<boolean>();
  // The message to show when the microphone is refused, missing or cannot start.
  readonly failed = output<string>();

  protected readonly recording = signal(false);
  // True while the browser asks the user for the microphone.
  protected readonly starting = signal(false);
  // The loudness of the microphone right now, from 0 to 1, for the meter.
  protected readonly level = signal(0);
  protected readonly percent = computed(() => Math.round(this.level() * 100));

  private stream: MediaStream | null = null;
  private context: AudioContext | null = null;
  private recorder: MediaRecorder | null = null;
  private frame = 0;
  private timer: ReturnType<typeof setTimeout> | undefined;
  private destroyed = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.stop();
    });
  }

  protected toggle(): void {
    if (this.recording()) {
      this.stop();
    } else {
      void this.start();
    }
  }

  private async start(): Promise<void> {
    // Without a secure address (https or localhost) the browser has no mediaDevices.
    if (navigator.mediaDevices === undefined || typeof MediaRecorder === 'undefined') {
      this.failed.emit(UNSUPPORTED);
      return;
    }
    this.starting.set(true);
    let stream: MediaStream;
    try {
      stream = await navigator.mediaDevices.getUserMedia({ audio: true });
    } catch (error) {
      if (!this.destroyed) {
        this.starting.set(false);
        this.failed.emit(failureMessage(error));
      }
      return;
    }
    this.starting.set(false);
    // The user left the page while the browser was asking: turn the microphone off at once.
    if (this.destroyed) {
      stream.getTracks().forEach((track) => track.stop());
      return;
    }
    this.stream = stream;

    const chunks: Blob[] = [];
    const recorder = new MediaRecorder(stream);
    recorder.ondataavailable = (event) => chunks.push(event.data);
    // Called after stop(); the last chunk arrives just before it.
    recorder.onstop = () => {
      if (!this.destroyed && chunks.length > 0) {
        this.recorded.emit(new Blob(chunks, { type: recorder.mimeType || chunks[0].type }));
      }
      this.release();
    };
    this.recorder = recorder;
    recorder.start();

    // The meter: an AnalyserNode listens to the microphone, and every frame the loudest sample of
    // the last moment becomes the level.
    this.context = new AudioContext();
    const analyser = this.context.createAnalyser();
    this.context.createMediaStreamSource(stream).connect(analyser);
    const samples = new Float32Array(analyser.fftSize);
    const measure = () => {
      analyser.getFloatTimeDomainData(samples);
      this.level.set(peaks(samples, 1)[0]);
      this.frame = requestAnimationFrame(measure);
    };
    measure();

    const maxSeconds = this.maxSeconds();
    if (maxSeconds !== null) {
      this.timer = setTimeout(() => this.stop(), maxSeconds * 1000);
    }
    this.recording.set(true);
    this.recordingChange.emit(true);
  }

  // "Zaustavi", the time limit and leaving the page: the recorder finishes its recording (and
  // sends it from onstop), and the microphone and the AudioContext are turned off right away.
  private stop(): void {
    if (this.recorder?.state === 'recording') {
      this.recorder.stop();
    }
    this.release();
  }

  // Safe to call more than once: it turns off only what is still on.
  private release(): void {
    cancelAnimationFrame(this.frame);
    clearTimeout(this.timer);
    this.stream?.getTracks().forEach((track) => track.stop());
    this.stream = null;
    void this.context?.close();
    this.context = null;
    this.recorder = null;
    this.level.set(0);
    if (this.recording()) {
      this.recording.set(false);
      if (!this.destroyed) {
        this.recordingChange.emit(false);
      }
    }
  }
}

function failureMessage(error: unknown): string {
  const name = error instanceof DOMException ? error.name : '';
  if (name === 'NotAllowedError' || name === 'SecurityError') {
    return DENIED;
  }
  if (name === 'NotFoundError' || name === 'OverconstrainedError') {
    return MISSING;
  }
  return FAILED;
}
