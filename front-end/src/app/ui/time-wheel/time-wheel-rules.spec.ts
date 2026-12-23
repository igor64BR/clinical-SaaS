import { hoursOf, minutesOf, stepIndex, withHour, withMinute } from './time-wheel-rules';

const FREE = ['09:00', '09:30', '10:00', '14:15'];

describe('time wheel rules', () => {
  it('lists only hours that have a free time', () => {
    expect(hoursOf(FREE)).toEqual(['09', '10', '14']);
  });

  it('lists only free minutes of the hour', () => {
    expect(minutesOf(FREE, '09')).toEqual(['00', '30']);
    expect(minutesOf(FREE, '11')).toEqual([]);
  });

  it('keeps the minute when the new hour has it, otherwise takes the first free one', () => {
    expect(withHour(FREE, '09:30', '10')).toBe('10:00');
    expect(withHour(['09:30', '10:30'], '09:30', '10')).toBe('10:30');
    expect(withHour(FREE, '09:00', '11')).toBeNull();
  });

  it('never produces a minute that is not free', () => {
    expect(withMinute(FREE, '09:00', '30')).toBe('09:30');
    expect(withMinute(FREE, '10:00', '30')).toBeNull();
    expect(withMinute(FREE, null, '30')).toBeNull();
  });

  it('moves by key and clamps at the ends', () => {
    expect(stepIndex('ArrowDown', 0, 3)).toBe(1);
    expect(stepIndex('ArrowDown', 2, 3)).toBe(2);
    expect(stepIndex('ArrowUp', 0, 3)).toBe(0);
    expect(stepIndex('End', 0, 5)).toBe(4);
    expect(stepIndex('Home', 3, 5)).toBe(0);
    expect(stepIndex('PageDown', 0, 10)).toBe(3);
    expect(stepIndex('a', 0, 3)).toBeNull();
  });
});
