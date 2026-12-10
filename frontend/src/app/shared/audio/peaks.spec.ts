import { peaks } from './peaks';

describe('peaks', () => {
  it('is the loudest sample of each equal part, without its sign', () => {
    const samples = new Float32Array([0.1, -0.5, 0.25, 0.2, -0.75, 0]);

    expect(peaks(samples, 3)).toEqual([0.5, 0.25, 0.75]);
  });

  it('is a single bar with the loudest sample of the whole sound for a count of one', () => {
    const samples = new Float32Array([0.25, -0.5, 0.125]);

    expect(peaks(samples, 1)).toEqual([0.5]);
  });

  it('counts a sample louder than 1, in either direction, as 1', () => {
    const samples = new Float32Array([1.5, -2]);

    expect(peaks(samples, 2)).toEqual([1, 1]);
  });

  it('gives as many bars as asked for when there are fewer samples than bars', () => {
    const samples = new Float32Array([0.5, -0.25]);

    expect(peaks(samples, 4)).toEqual([0.5, 0.5, 0.25, 0.25]);
  });

  it('gives silent bars for no samples, and no bars for a count of zero', () => {
    expect(peaks(new Float32Array(0), 3)).toEqual([0, 0, 0]);
    expect(peaks(new Float32Array([0.5]), 0)).toEqual([]);
  });
});
