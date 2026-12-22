import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';

// The part of a sound that stays after trimming, in seconds from its start. The sound itself is
// never cut: the page stores the range with the version and gives it to the player and the
// waveform.
export interface AudioRange {
  start: number;
  end: number;
}

// The exception to the Angular subset (see README.md): ElementRef, afterNextRender, effect() and
// DestroyRef drive the <audio> element, which the template cannot seek, play or pause by binding.
// While it plays, requestAnimationFrame reads its position for the positionChange output and stops it
// at the end of the range. Pages use only the inputs and the outputs.
@Component({
  selector: 'app-audio-player',
  styleUrl: './audio-player.scss',
  templateUrl: './audio-player.html',
})
export class AudioPlayer {
  // The address of the sound: a stored file or URL.createObjectURL of a recording.
  readonly src = input.required<string>();
  // When set, playing starts at range.start and stops at range.end.
  readonly range = input<AudioRange | null>(null);
  // The second to jump to, such as the one the waveform's seek sends.
  readonly seekTo = input<number | null>(null);

  // The position in seconds, while playing and after every jump, for the waveform.
  readonly positionChange = output<number>();
  // The sound, or its range, played to the end.
  readonly playbackEnd = output<void>();

  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly audio = signal<HTMLAudioElement | undefined>(undefined);
  private frame = 0;
  // Whether ended was already sent for this playing: the end of the range and the end of the
  // sound can come together when the range reaches the end.
  private endSent = false;

  constructor() {
    afterNextRender(() => {
      this.audio.set(
        (this.host.nativeElement as HTMLElement).querySelector('audio') as HTMLAudioElement,
      );
    });

    // A new range moves a position outside it to its start.
    effect(() => {
      const audio = this.audio();
      const range = this.range();
      if (audio !== undefined && range !== null && !this.isInside(audio.currentTime, range)) {
        this.moveTo(audio, range.start);
      }
    });

    // The page passes the waveform's seek through here; a second outside the range is moved into it.
    effect(() => {
      const audio = this.audio();
      const second = this.seekTo();
      if (audio === undefined || second === null) {
        return;
      }
      const range = untracked(() => this.range());
      const target = range === null ? second : Math.min(Math.max(second, range.start), range.end);
      this.moveTo(audio, target);
    });

    inject(DestroyRef).onDestroy(() => {
      cancelAnimationFrame(this.frame);
      this.audio()?.pause();
    });
  }

  // "Pusti od početka": back to the start of the range (or of the sound), and play.
  protected playFromStart(): void {
    const audio = this.audio();
    if (audio !== undefined) {
      this.moveTo(audio, this.range()?.start ?? 0);
      this.play(audio);
    }
  }

  // A new sound starts at the start of the range.
  protected onLoadedMetadata(): void {
    const audio = this.audio();
    if (audio !== undefined) {
      this.moveTo(audio, this.range()?.start ?? 0);
    }
  }

  // The native play button: outside the range it plays from the range's start.
  protected onPlay(): void {
    const audio = this.audio();
    if (audio === undefined) {
      return;
    }
    const range = this.range();
    if (range !== null && !this.isInside(audio.currentTime, range)) {
      this.moveTo(audio, range.start);
    }
    this.endSent = false;
    cancelAnimationFrame(this.frame);
    this.follow(audio);
  }

  protected onPause(): void {
    cancelAnimationFrame(this.frame);
    const audio = this.audio();
    // At the end of the range the position was already sent, before ended.
    if (audio !== undefined && !this.endSent) {
      this.positionChange.emit(audio.currentTime);
    }
  }

  // The end of the sound itself; the end of a shorter range is caught in follow().
  protected onEnded(): void {
    cancelAnimationFrame(this.frame);
    this.sendEnd();
  }

  protected onSeeked(): void {
    const audio = this.audio();
    if (audio !== undefined) {
      this.positionChange.emit(audio.currentTime);
    }
  }

  // Every frame while playing: send the position, and stop at the end of the range.
  private follow(audio: HTMLAudioElement): void {
    const range = this.range();
    if (range !== null && audio.currentTime >= range.end) {
      audio.pause();
      this.positionChange.emit(range.end);
      this.sendEnd();
      return;
    }
    this.positionChange.emit(audio.currentTime);
    this.frame = requestAnimationFrame(() => this.follow(audio));
  }

  private sendEnd(): void {
    if (!this.endSent) {
      this.endSent = true;
      this.playbackEnd.emit();
    }
  }

  private play(audio: HTMLAudioElement): void {
    // A sound that cannot be played shows its error in the native controls.
    audio.play().catch(() => undefined);
  }

  private moveTo(audio: HTMLAudioElement, second: number): void {
    audio.currentTime = second;
    this.positionChange.emit(second);
  }

  // The end is outside, so a range played to its end starts again from its start.
  private isInside(second: number, range: AudioRange): boolean {
    return second >= range.start && second < range.end;
  }
}
