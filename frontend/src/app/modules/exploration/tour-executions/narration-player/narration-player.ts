import { Component, computed, input, output, signal } from '@angular/core';
import { AudioPlayer, AudioRange } from '../../../../shared/audio/audio-player';
import { formatNumber } from '../../../../shared/util/format';
import { PlayableNarrationDto } from '../../api/exploration-api-types';

// A step of the position longer than this is a jump, not playing, so it does not count as heard.
const MAX_PLAYED_STEP_IN_SECONDS = 0.5;

// The mini-player of a key point's story over the map. It plays the story, only the part the
// author kept when the take is trimmed, shows its text on request, and raises how many seconds
// were heard once a playback ends: when the story plays to the end, or when the tourist closes the
// player in the middle of it. A pause is not the end of a playback, so pausing and going on is
// still one playback.
@Component({
  imports: [AudioPlayer],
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

  protected readonly range = computed<AudioRange | null>(() => {
    const story = this.story();
    return story.trimStartInSeconds === null || story.trimEndInSeconds === null
      ? null
      : { start: story.trimStartInSeconds, end: story.trimEndInSeconds };
  });

  // The seconds heard in the playback under way; null when none is under way.
  private readonly heard = signal<number | null>(null);
  // The last position the player sent, to tell playing from a jump.
  private lastPosition: number | null = null;

  protected audioAddress(): string {
    return `/api/exploration/narration-audio/${this.story().audioFileName}`;
  }

  protected duration(): string {
    return `${formatNumber(this.story().durationInSeconds)} s`;
  }

  // Only small steps forward are playing, so skipping ahead does not count as heard. The first
  // step forward starts a playback.
  protected onPosition(second: number): void {
    const last = this.lastPosition;
    this.lastPosition = second;
    if (last === null) {
      return;
    }
    const step = second - last;
    if (step > 0 && step <= MAX_PLAYED_STEP_IN_SECONDS) {
      this.heard.set((this.heard() ?? 0) + step);
    }
  }

  // The player stays open after the end, so the tourist can play the story again from the start;
  // that is a new playback.
  protected onPlaybackEnd(): void {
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
