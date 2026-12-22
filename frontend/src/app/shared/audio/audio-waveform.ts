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
} from '@angular/core';
import type { AudioRange } from './audio-player';

// The width of the line that marks the player's position, in CSS pixels.
const PROGRESS_LINE_WIDTH = 2;

// The exception to the Angular subset (see README.md): ElementRef, afterNextRender, effect() and
// DestroyRef draw on a <canvas>, which the template cannot fill by binding, and redraw it when
// the inputs or the width change (ResizeObserver). Pages use only the inputs and the output.
@Component({
  selector: 'app-audio-waveform',
  styleUrl: './audio-waveform.scss',
  templateUrl: './audio-waveform.html',
})
export class AudioWaveform {
  // The bars of the waveform, each from 0 to 1, as decodePeaks returns them.
  readonly peaks = input.required<number[]>();
  // The duration of the sound in seconds, to place range and progress.
  readonly duration = input.required<number>();
  // The part of the sound that stays after trimming; the bars outside it are drawn muted.
  readonly range = input<AudioRange | null>(null);
  // The player's position in seconds, drawn as a vertical line.
  readonly progress = input<number | null>(null);

  // The second the user clicked on.
  readonly seek = output<number>();

  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly canvas = signal<HTMLCanvasElement | undefined>(undefined);
  // The width of the host in CSS pixels; the canvas is redrawn when it changes.
  private readonly width = signal(0);
  private resizeObserver: ResizeObserver | undefined;

  constructor() {
    afterNextRender(() => {
      const host = this.host.nativeElement as HTMLElement;
      this.resizeObserver = new ResizeObserver(() => this.width.set(host.clientWidth));
      this.resizeObserver.observe(host);
      this.width.set(host.clientWidth);
      this.canvas.set(host.querySelector('canvas') as HTMLCanvasElement);
    });

    // The canvas is outside what the template binds, so an effect redraws it when an input or
    // the width changes.
    effect(() => {
      const canvas = this.canvas();
      if (canvas !== undefined) {
        this.draw(
          canvas,
          this.width(),
          this.peaks(),
          this.duration(),
          this.range(),
          this.progress(),
        );
      }
    });

    inject(DestroyRef).onDestroy(() => this.resizeObserver?.disconnect());
  }

  protected onClick(event: MouseEvent): void {
    const canvas = event.target as HTMLCanvasElement;
    const duration = this.duration();
    if (canvas.clientWidth === 0 || !(duration > 0) || !Number.isFinite(duration)) {
      return;
    }
    const share = Math.min(Math.max(event.offsetX / canvas.clientWidth, 0), 1);
    this.seek.emit(share * duration);
  }

  private draw(
    canvas: HTMLCanvasElement,
    width: number,
    bars: number[],
    duration: number,
    range: AudioRange | null,
    progress: number | null,
  ): void {
    // The canvas has as many pixels as the screen, so the bars stay sharp on a high-density display.
    const scale = window.devicePixelRatio || 1;
    const height = canvas.clientHeight;
    canvas.width = Math.round(width * scale);
    canvas.height = Math.round(height * scale);
    const context = canvas.getContext('2d');
    if (context === null) {
      return;
    }
    context.setTransform(scale, 0, 0, scale, 0, 0);
    context.clearRect(0, 0, width, height);
    const timed = duration > 0 && Number.isFinite(duration);

    const kept = this.token('--color-accent');
    const muted = this.token('--color-control-border');
    const barWidth = width / Math.max(bars.length, 1);
    // A gap between the bars, unless they are too thin to have one.
    const gap = barWidth > 3 ? 1 : 0;
    bars.forEach((bar, i) => {
      // A bar is kept when the middle of its time is inside the range.
      const middle = ((i + 0.5) / bars.length) * duration;
      const inside = range === null || !timed || (middle >= range.start && middle <= range.end);
      context.fillStyle = inside ? kept : muted;
      // Silence is still a thin line, so the waveform never disappears.
      const barHeight = Math.max(bar * height, 1);
      context.fillRect(i * barWidth, (height - barHeight) / 2, barWidth - gap, barHeight);
    });

    if (progress !== null && timed) {
      const x = Math.min(Math.max(progress / duration, 0), 1) * width;
      context.fillStyle = this.token('--color-text');
      context.fillRect(Math.min(x, width - PROGRESS_LINE_WIDTH), 0, PROGRESS_LINE_WIDTH, height);
    }
  }

  // A colour token's value: the canvas takes colours as strings, not as var(--...).
  private token(name: string): string {
    return getComputedStyle(this.host.nativeElement).getPropertyValue(name).trim();
  }
}
