import { Component, input, output, signal } from '@angular/core';
import { formatNumber } from '../../../../shared/util/format';
import { PlayableNarrationDto } from '../../api/exploration-api-types';

// The mini-player of a key point's story over the map. It plays the story, shows its text on
// request, and raises how many seconds were heard once a playback ends: when the story plays to
// the end, or when the tourist closes the player in the middle of it. A pause is not the end of a
// playback, so pausing and going on is still one playback.
@Component({
  selector: 'app-narration-player',
  styleUrl: './narration-player.scss',
  templateUrl: './narration-player.html',
})
export class NarrationPlayer {
  readonly keyPointName = input.required<string>();
  readonly story = input.required<PlayableNarrationDto>();

  // The seconds heard in one finished playback.
  readonly listened = output<number>();
  readonly closed = output<void>();

  protected readonly transcriptOpen = signal(false);

  // The seconds heard in the playback under way; null when none is under way.
  private readonly heard = signal<number | null>(null);

  protected audioAddress(): string {
    return `/api/exploration/narration-audio/${this.story().audioFileName}`;
  }

  protected duration(): string {
    return `${formatNumber(this.story().durationInSeconds)} s`;
  }

  protected onPlay(): void {
    if (this.heard() === null) {
      this.heard.set(0);
    }
  }

  // The player keeps the stretches it actually played, so skipping ahead does not count as heard.
  protected onTimeUpdate(event: Event): void {
    if (this.heard() === null) {
      return;
    }
    const played = (event.target as HTMLAudioElement).played;
    let seconds = 0;
    for (let index = 0; index < played.length; index++) {
      seconds += played.end(index) - played.start(index);
    }
    this.heard.set(seconds);
  }

  // The player stays open after the end, so the tourist can play the story again from the start;
  // that is a new playback.
  protected onEnded(): void {
    this.finishPlayback();
  }

  protected close(): void {
    this.finishPlayback();
    this.closed.emit();
  }

  private finishPlayback(): void {
    const seconds = this.heard();
    this.heard.set(null);
    if (seconds !== null && seconds > 0) {
      this.listened.emit(Math.min(seconds, this.story().durationInSeconds));
    }
  }
}
