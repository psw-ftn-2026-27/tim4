import { Component, input, output, signal } from '@angular/core';
import { formatNumber } from '../../../../shared/util/format';
import { PlayableNarrationDto } from '../../api/exploration-api-types';

// The mini-player of a key point's story over the map. It plays the story, only the part the
// author kept when the take is trimmed, shows its text on request, and raises how many seconds
// were heard once a playback ends: when the story plays to the end, or when the tourist closes the
// player in the middle of it. A pause is not the end of a playback, so pausing and going on is
// still one playback.
// It uses a plain <audio> rather than the shared player: the browser keeps sending timeupdate while
// the screen is locked, so a tourist walking with the phone in a pocket still has the seconds
// counted, and the story starts playing as soon as the player opens.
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

  // A trimmed take asks the browser to start at the part's start (#t=start,end); the end is
  // enforced in onTimeUpdate, because a browser only pauses there and some do not at all.
  protected audioAddress(): string {
    const story = this.story();
    const address = `/api/exploration/narration-audio/${story.audioFileName}`;
    return story.trimStartInSeconds === null || story.trimEndInSeconds === null
      ? address
      : `${address}#t=${story.trimStartInSeconds},${story.trimEndInSeconds}`;
  }

  protected duration(): string {
    return `${formatNumber(this.story().durationInSeconds)} s`;
  }

  // Playing again after the end of the part starts from its start.
  protected onPlay(event: Event): void {
    const audio = event.target as HTMLAudioElement;
    if (audio.currentTime < this.partStart() || audio.currentTime >= this.partEnd()) {
      audio.currentTime = this.partStart();
    }
    if (this.heard() === null) {
      this.heard.set(0);
    }
  }

  // The player keeps the stretches it actually played, so skipping ahead does not count as heard,
  // and only what lies inside the part counts.
  protected onTimeUpdate(event: Event): void {
    const audio = event.target as HTMLAudioElement;
    if (this.heard() === null) {
      return;
    }
    const played = audio.played;
    let seconds = 0;
    for (let index = 0; index < played.length; index++) {
      const from = Math.max(played.start(index), this.partStart());
      const to = Math.min(played.end(index), this.partEnd());
      seconds += Math.max(to - from, 0);
    }
    this.heard.set(seconds);

    if (audio.currentTime >= this.partEnd()) {
      audio.pause();
      this.finishPlayback();
    }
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

  private partStart(): number {
    return this.story().trimStartInSeconds ?? 0;
  }

  private partEnd(): number {
    return this.story().trimEndInSeconds ?? Number.POSITIVE_INFINITY;
  }

  private finishPlayback(): void {
    const seconds = this.heard();
    this.heard.set(null);
    if (seconds !== null && seconds > 0) {
      this.listened.emit(Math.min(seconds, this.story().durationInSeconds));
    }
  }
}
