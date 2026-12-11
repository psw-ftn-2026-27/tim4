// A made-up sound for the style guide, so the waveform and the player have something to show
// before anything is recorded and without calling the server: a quiet tone whose loudness rises
// and falls like syllables of speech.
export const MOCK_SAMPLE_RATE = 8000;
export const MOCK_SECONDS = 8;

export function mockSamples(): Float32Array {
  const samples = new Float32Array(MOCK_SAMPLE_RATE * MOCK_SECONDS);
  for (let i = 0; i < samples.length; i++) {
    const second = i / MOCK_SAMPLE_RATE;
    const syllables = Math.abs(Math.sin(Math.PI * 1.7 * second));
    const phrases = 0.55 + 0.45 * Math.sin(second * 1.3);
    samples[i] = 0.8 * syllables * phrases * Math.sin(2 * Math.PI * 220 * second);
  }
  return samples;
}

// The samples as a WAV file (16-bit PCM, one channel), which every browser's <audio> plays.
export function wavBlob(samples: Float32Array): Blob {
  const view = new DataView(new ArrayBuffer(44 + samples.length * 2));
  const text = (offset: number, value: string) =>
    [...value].forEach((letter, i) => view.setUint8(offset + i, letter.charCodeAt(0)));
  text(0, 'RIFF');
  view.setUint32(4, 36 + samples.length * 2, true);
  text(8, 'WAVE');
  text(12, 'fmt ');
  view.setUint32(16, 16, true); // size of the format block
  view.setUint16(20, 1, true); // PCM
  view.setUint16(22, 1, true); // one channel
  view.setUint32(24, MOCK_SAMPLE_RATE, true);
  view.setUint32(28, MOCK_SAMPLE_RATE * 2, true); // bytes per second
  view.setUint16(32, 2, true); // bytes per sample
  view.setUint16(34, 16, true); // bits per sample
  text(36, 'data');
  view.setUint32(40, samples.length * 2, true);
  samples.forEach((sample, i) => view.setInt16(44 + i * 2, Math.round(sample * 0x7fff), true));
  return new Blob([view], { type: 'audio/wav' });
}
