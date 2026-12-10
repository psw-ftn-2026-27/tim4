import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AudioPlayer, AudioRange } from '../../../shared/audio/audio-player';
import { AudioRecorder } from '../../../shared/audio/audio-recorder';
import { AudioWaveform } from '../../../shared/audio/audio-waveform';
import { decodePeaks } from '../../../shared/audio/decode-peaks';
import { peaks } from '../../../shared/audio/peaks';
import { formatNumber } from '../../../shared/util/format';
import { MOCK_SECONDS, mockSamples, wavBlob } from './mock-sound';

// How many bars the waveform has.
const PEAK_COUNT = 160;
// The longest recording on this page, in seconds.
const MAX_SECONDS = 30;

// What the waveform and the player show: the made-up sound or the last recording.
interface Sound {
  src: string;
  peaks: number[];
  duration: number;
  recorded: boolean;
}

// The living example of shared/audio: the recorder with the real microphone (no server is
// called), the waveform and the player. The page holds the state, as a module page would: the
// sound, the trimming and the position. A new recording replaces the made-up sound.
@Component({
  imports: [AudioPlayer, AudioRecorder, AudioWaveform, RouterLink],
  selector: 'app-audio-view',
  styleUrl: './audio-view.scss',
  templateUrl: './audio-view.html',
})
export class AudioView {
  protected readonly maxSeconds = MAX_SECONDS;

  protected readonly sound = signal<Sound>(mockSound());
  protected readonly recording = signal(false);
  protected readonly error = signal<string | null>(null);

  // Trimming keeps the middle of the sound, from a fifth to four fifths of it.
  protected readonly trimmed = signal(false);
  protected readonly range = computed<AudioRange | null>(() => {
    const duration = this.sound().duration;
    return this.trimmed() ? { start: duration * 0.2, end: duration * 0.8 } : null;
  });

  protected readonly progress = signal<number | null>(null);
  protected readonly seekTo = signal<number | null>(null);
  protected readonly ended = signal(false);
  protected readonly positionText = computed(
    () => `${formatNumber(this.progress() ?? 0)} s od ${formatNumber(this.sound().duration)} s`,
  );

  protected onRecordingChange(recording: boolean): void {
    this.recording.set(recording);
    if (recording) {
      this.error.set(null);
    }
  }

  protected async useRecording(recording: Blob): Promise<void> {
    try {
      const decoded = await decodePeaks(recording, PEAK_COUNT);
      // The old address would keep its sound in memory until the tab is closed.
      URL.revokeObjectURL(this.sound().src);
      this.sound.set({
        src: URL.createObjectURL(recording),
        peaks: decoded.peaks,
        duration: decoded.duration,
        recorded: true,
      });
      this.progress.set(null);
      this.seekTo.set(null);
      this.ended.set(false);
    } catch {
      this.error.set('Snimak nije moguće pročitati. Pokušajte ponovo.');
    }
  }

  protected onProgress(second: number): void {
    this.progress.set(second);
    this.ended.set(false);
  }
}

function mockSound(): Sound {
  const samples = mockSamples();
  return {
    src: URL.createObjectURL(wavBlob(samples)),
    peaks: peaks(samples, PEAK_COUNT),
    duration: MOCK_SECONDS,
    recorded: false,
  };
}
