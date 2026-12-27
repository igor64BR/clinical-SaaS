import { amountsFor, clampHours, splitHours, toHours } from './duration-rules';

describe('duration rules', () => {
  it('opens multiples of a day in days', () => {
    expect(splitHours(48)).toEqual({ amount: 2, unit: 'days' });
    expect(splitHours(36)).toEqual({ amount: 36, unit: 'hours' });
    expect(splitHours(0)).toEqual({ amount: 0, unit: 'hours' });
  });

  it('converts to hours', () => {
    expect(toHours(3, 'days')).toBe(72);
    expect(toHours(5, 'hours')).toBe(5);
  });

  it('lists only amounts inside the range', () => {
    expect(amountsFor('days', 0, 168)).toEqual([0, 1, 2, 3, 4, 5, 6, 7]);
    expect(amountsFor('hours', 0, 168)).toHaveLength(169);
  });

  it('clamps typed values', () => {
    expect(clampHours(200, 'hours', 0, 168)).toBe(168);
    expect(clampHours(-3, 'hours', 0, 168)).toBe(0);
    expect(clampHours(9, 'days', 0, 168)).toBe(168);
    expect(clampHours(2.7, 'hours', 0, 168)).toBe(2);
    expect(clampHours(Number.NaN, 'hours', 0, 168)).toBe(0);
  });
});
