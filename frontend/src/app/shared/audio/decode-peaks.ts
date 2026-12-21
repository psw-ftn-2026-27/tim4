import { peaks } from './peaks';

// The bars of the waveform and the duration in seconds of a recording (a Blob from
// AudioRecorder) or of a stored sound (its address). The browser decodes the sound with
// decodeAudioData; a stereo sound takes the louder channel for each bar. It rejects when the
// sound cannot be read or decoded.
export async function decodePeaks(
  src: Blob | string,
  count: number,
): Promise<{ peaks: number[]; duration: number }> {
  const data =
    typeof src === 'string' ? await (await fetch(src)).arrayBuffer() : await src.arrayBuffer();
  const context = new AudioContext();
  try {
    const sound = await context.decodeAudioData(data);
    let bars = peaks(sound.getChannelData(0), count);
    for (let channel = 1; channel < sound.numberOfChannels; channel++) {
      const other = peaks(sound.getChannelData(channel), count);
      bars = bars.map((bar, i) => Math.max(bar, other[i]));
    }
    return { peaks: bars, duration: sound.duration };
  } finally {
    // An open AudioContext holds on to the sound device.
    void context.close();
  }
}
