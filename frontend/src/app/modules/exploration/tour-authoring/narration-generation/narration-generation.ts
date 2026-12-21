import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';

// The platform's voices: the code the server stores and the name the author sees.
export type SpeechVoiceCode = 'sr-zenski' | 'sr-muski';

export const VOICE_LABELS: Record<SpeechVoiceCode, string> = {
  'sr-zenski': 'Ženski glas',
  'sr-muski': 'Muški glas',
};

// The same speed range the platform allows; 1 is the voice's normal speed.
export const MIN_SPEED = 0.5;
export const MAX_SPEED = 2;

export interface NarrationGenerationValue {
  transcript: string;
  voice: SpeechVoiceCode;
  speed: number | null;
}

// The fields of a take spoken from text on the server. The page owns the form() and sends the
// command.
@Component({
  imports: [FormField],
  selector: 'app-narration-generation',
  styleUrl: './narration-generation.scss',
  templateUrl: './narration-generation.html',
})
export class NarrationGeneration {
  readonly fields = input.required<FieldTree<NarrationGenerationValue>>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  // Any edit of a field, so the page can drop the server's answer to the previous values.
  readonly changed = output<void>();
  readonly generate = output<void>();

  protected readonly voices = Object.entries(VOICE_LABELS) as [SpeechVoiceCode, string][];

  protected submit(event: Event): void {
    event.preventDefault();
    const form = this.fields()();
    if (!form.valid()) {
      form.markAsTouched();
      return;
    }
    this.generate.emit();
  }
}
