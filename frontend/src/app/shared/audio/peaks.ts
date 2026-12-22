// The waveform of a sound as `count` bars: the samples are split into `count` equal parts, and
// each bar is the loudest sample of its part, without its sign. A sample of decoded audio is
// between -1 and 1, so a bar is between 0 and 1; a louder sample (clipping) counts as 1. No count
// gives no bars, and no samples give `count` silent bars.
export function peaks(samples: Float32Array, count: number): number[] {
  const bars: number[] = [];
  for (let i = 0; i < count; i++) {
    // With more bars than samples, a part would be empty, so it takes the sample it starts at.
    const start = Math.floor((i * samples.length) / count);
    const end = Math.max(start + 1, Math.floor(((i + 1) * samples.length) / count));
    let loudest = 0;
    for (let j = start; j < end && j < samples.length; j++) {
      loudest = Math.max(loudest, Math.abs(samples[j]));
    }
    bars.push(Math.min(loudest, 1));
  }
  return bars;
}
