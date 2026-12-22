import { Component, computed, input, signal } from '@angular/core';
import { AudioPlayer } from '../../../../shared/audio/audio-player';
import { AudioWaveform } from '../../../../shared/audio/audio-waveform';
import { formatDate, formatNumber } from '../../../../shared/util/format';
import { NarrationTakeDto } from '../../api/exploration-api-types';
import { SpeechVoiceCode, VOICE_LABELS } from '../narration-generation/narration-generation';
import { SOURCE_LABELS } from '../narration-takes/narration-takes';
import { takeRange } from '../narration-trim/narration-trim';

// The waveform of a take, read by the page from its sound; null while it is being read.
export interface DecodedSound {
  peaks: number[];
  duration: number;
}

// One version of a key point's story to listen to: its waveform with the player under it.
// The position and the clicked second belong only to this player, so they stay here.
@Component({
  imports: [AudioPlayer, AudioWaveform],
  selector: 'app-take-preview',
  styleUrl: './take-preview.scss',
  templateUrl: './take-preview.html',
})
export class TakePreview {
  readonly take = input.required<NarrationTakeDto>();
  // The take's place among the key point's versions, counted from 1.
  readonly number = input.required<number>();
  readonly isActive = input(false);
  readonly sound = input<DecodedSound | null>(null);
  readonly failed = input(false);

  protected readonly progress = signal<number | null>(null);
  protected readonly seekTo = signal<number | null>(null);
  protected readonly sourceLabels = SOURCE_LABELS;
  // A trimmed take is heard, and drawn, the way tourists hear it.
  protected readonly range = computed(() => takeRange(this.take()));

  protected audioAddress(): string {
    return `/api/exploration/narration-audio/${this.take().audioFileName}`;
  }

  protected details(): string {
    const take = this.take();
    const parts = [
      this.sourceLabels[take.source],
      `${formatNumber(take.durationInSeconds)} s`,
      formatDate(take.createdAt),
    ];
    const range = this.range();
    if (range !== null) {
      parts.push(`skraćena na ${formatNumber(range.end - range.start)} s`);
    }
    if (take.voice !== null && take.speed !== null) {
      const name = VOICE_LABELS[take.voice as SpeechVoiceCode] ?? take.voice;
      parts.push(`${name}, brzina ${formatNumber(take.speed)}`);
    }
    return parts.join(' · ');
  }
}
