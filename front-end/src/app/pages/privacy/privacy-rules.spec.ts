import { privacyRequest } from '../../../testing/msw/privacy';
import {
  dueState,
  exportFileName,
  exportState,
  hasOpenOfType,
  isValidText,
  nameMatches,
} from './privacy-rules';

const NOW = new Date('2026-12-25T12:00:00Z');

describe('privacy rules', () => {
  it('disables a type only while a request of that type is open', () => {
    const list = [
      privacyRequest({ type: 'export', status: 'open' }),
      privacyRequest({ id: 'r2', type: 'correction', status: 'done' }),
    ];
    expect(hasOpenOfType(list, 'export')).toBe(true);
    expect(hasOpenOfType(list, 'correction')).toBe(false);
    expect(hasOpenOfType(list, 'erasure')).toBe(false);
  });

  it('highlights a deadline within 3 days and a past one', () => {
    const at = (iso: string, status = 'open') => privacyRequest({ dueAt: iso, status });
    expect(dueState(at('2027-01-10T12:00:00Z'), NOW)).toBe('ok');
    expect(dueState(at('2026-12-28T12:00:00Z'), NOW)).toBe('soon');
    expect(dueState(at('2026-12-27T00:00:00Z'), NOW)).toBe('soon');
    expect(dueState(at('2026-12-24T12:00:00Z'), NOW)).toBe('overdue');
    expect(dueState(at('2026-12-24T12:00:00Z', 'done'), NOW)).toBe('closed');
  });

  it('tells a ready export from an expired one', () => {
    const done = { type: 'export', status: 'done', exportId: 'e-1' };
    expect(
      exportState(privacyRequest({ ...done, exportExpiresAt: '2027-01-01T00:00:00Z' }), NOW),
    ).toBe('ready');
    expect(
      exportState(privacyRequest({ ...done, exportExpiresAt: '2026-12-24T00:00:00Z' }), NOW),
    ).toBe('expired');
    expect(exportState(privacyRequest({ type: 'export', status: 'open' }), NOW)).toBe('none');
    expect(exportState(privacyRequest({ type: 'correction', status: 'done' }), NOW)).toBe('none');
  });

  it('requires the typed patient name, ignoring case and extra spaces', () => {
    expect(nameMatches('ana  paula souza ', 'Ana Paula Souza')).toBe(true);
    expect(nameMatches('Ana Paula', 'Ana Paula Souza')).toBe(false);
    expect(nameMatches('', '')).toBe(false);
  });

  it('validates free text by trimmed length', () => {
    expect(isValidText('         curto')).toBe(false);
    expect(isValidText('texto com tamanho')).toBe(true);
    expect(isValidText('ok', 1)).toBe(true);
  });

  it('names the export file by date', () => {
    expect(exportFileName(NOW)).toBe('meus-dados-2026-12-25.json');
  });
});
