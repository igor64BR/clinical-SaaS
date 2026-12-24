import { errorKey } from './payment-panel.component';
import {
  centsToMasked,
  formatBrl,
  maskBrl,
  parseBrlCents,
  presetDays,
  windowOf,
} from './payments-rules';

describe('BRL mask', () => {
  it('masks digits progressively', () => {
    expect(maskBrl('5')).toBe('0,05');
    expect(maskBrl('50')).toBe('0,50');
    expect(maskBrl('20000')).toBe('200,00');
    expect(maskBrl('1234567')).toBe('12.345,67');
    expect(maskBrl('abc')).toBe('');
  });

  it('round-trips cents', () => {
    expect(parseBrlCents(centsToMasked(15000))).toBe(15000);
    expect(parseBrlCents('')).toBe(0);
    expect(formatBrl(20000)).toBe('R$ 200,00');
  });
});

describe('ledger window', () => {
  it('accepts 31 days and rejects 32 or reversed ranges', () => {
    expect(windowOf('2026-12-01', '2026-12-31', 'America/Sao_Paulo')).toMatchObject({
      from: '2026-12-01T03:00:00.000Z',
      to: '2027-01-01T03:00:00.000Z',
    });
    expect(windowOf('2026-11-01', '2026-12-31', 'America/Sao_Paulo')).toBe('tooLong');
    expect(windowOf('2026-12-31', '2026-12-01', 'America/Sao_Paulo')).toBe('invalid');
    expect(windowOf('', '', 'America/Sao_Paulo')).toBe('invalid');
  });

  it('computes presets from today', () => {
    expect(presetDays('today', '2026-12-23')).toEqual(['2026-12-23', '2026-12-23']);
    expect(presetDays('yesterday', '2026-12-23')).toEqual(['2026-12-22', '2026-12-22']);
    expect(presetDays('week', '2026-12-23')).toEqual(['2026-12-17', '2026-12-23']);
  });
});

describe('errorKey', () => {
  const fail = (status: number, errors: Record<string, string[]>) =>
    ({ ok: false, status, errors }) as const;

  it('maps 422 by field to a pt-BR key', () => {
    expect(errorKey(fail(422, { amountCents: ['x'] }), 'register')).toBe(
      'payments.errors.exceedsBalance',
    );
    expect(errorKey(fail(422, { amountCents: ['x'] }), 'refund')).toBe(
      'payments.errors.exceedsPaid',
    );
    expect(errorKey(fail(422, { appointment: ['x'] }), 'register')).toBe(
      'payments.errors.notPayable',
    );
    expect(errorKey(fail(500, {}), 'register')).toBe('payments.errors.generic');
  });
});
