import { Component, computed, input, signal } from '@angular/core';
import { AudioPlayer, AudioRange } from '../../../../shared/audio/audio-player';
import { AudioWaveform } from '../../../../shared/audio/audio-waveform';
import { KeyPointListeningAnalyticsDto } from '../../api/exploration-api-types';
import { DecodedSound } from '../take-preview/take-preview';

// One strip of a story's heatmap: the stretch of the story it covers and how many tourists
// stopped listening in it.
export interface HeatmapStrip {
  // The seconds from the start of the part tourists hear.
  start: number;
  from: string;
  to: string;
  stops: number;
  // From 0 (no stops) to 1 (the most stops of the story), the strip's colour strength.
  strength: number;
}

// The active take of one key point's story with its heatmap of stops drawn under the part
// tourists hear, and a player that plays that part. A click on a strip plays from it.
// The position and the clicked second belong only to this player, so they stay here.
@Component({
  imports: [AudioPlayer, AudioWaveform],
  selector: 'app-listening-detail',
  styleUrl: './listening-detail.scss',
  templateUrl: './listening-detail.html',
})
export class ListeningDetail {
  readonly keyPoint = input.required<KeyPointListeningAnalyticsDto>();
  readonly strips = input.required<HeatmapStrip[]>();
  readonly sound = input<DecodedSound | null>(null);
  readonly failed = input(false);

  protected readonly progress = signal<number | null>(null);
  protected readonly seekTo = signal<number | null>(null);

  protected readonly range = computed<AudioRange | null>(() => {
    const keyPoint = this.keyPoint();
    return keyPoint.trimStartInSeconds === null || keyPoint.trimEndInSeconds === null
      ? null
      : { start: keyPoint.trimStartInSeconds, end: keyPoint.trimEndInSeconds };
  });

  protected audioAddress(): string {
    return `/api/exploration/narration-audio/${this.keyPoint().audioFileName}`;
  }

  // Where the heard part starts under the waveform, as a share of its width in percent.
  protected offset(sound: DecodedSound): number {
    return Math.min(((this.range()?.start ?? 0) / sound.duration) * 100, 100);
  }

  // How much of the waveform's width the heard part takes, in percent.
  protected width(sound: DecodedSound): number {
    const length = this.keyPoint().durationInSeconds;
    return Math.min((length / sound.duration) * 100, 100 - this.offset(sound));
  }

  protected playFrom(strip: HeatmapStrip): void {
    this.seekTo.set((this.range()?.start ?? 0) + strip.start);
  }
}
