import { badgeLabel, relativeTime } from './relative-time';

describe('relativeTime', () => {
  const now = new Date('2026-12-24T12:00:00Z');
  const ago = (ms: number) => new Date(now.getTime() - ms).toISOString();

  it('says now under a minute', () => {
    expect(relativeTime(ago(10_000), now)).toBe('agora');
  });

  it('uses minutes, hours and days', () => {
    expect(relativeTime(ago(5 * 60_000), now)).toBe('há 5 minutos');
    expect(relativeTime(ago(3 * 3_600_000), now)).toBe('há 3 horas');
    expect(relativeTime(ago(86_400_000), now)).toBe('ontem');
  });

  it('falls back to the date after a week', () => {
    expect(relativeTime(ago(10 * 86_400_000), now)).toBe('14/12/2026');
  });
});

describe('badgeLabel', () => {
  it('caps at 99+', () => {
    expect(badgeLabel(3)).toBe('3');
    expect(badgeLabel(99)).toBe('99');
    expect(badgeLabel(100)).toBe('99+');
  });
});
