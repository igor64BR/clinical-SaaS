import { safeReturnUrl } from './return-url';

describe('safeReturnUrl', () => {
  it('keeps internal paths with query and hash', () => {
    expect(safeReturnUrl('/app/agendar')).toBe('/app/agendar');
    expect(safeReturnUrl('/app/unidades?x=1#a')).toBe('/app/unidades?x=1#a');
  });

  it.each([
    null,
    '',
    'https://evil.com',
    '//evil.com',
    '/\\evil.com',
    'javascript:alert(1)',
    'app/agendar',
    ' /app',
    '/%2F%2Fevil.com',
  ])('falls back to /app for %s', (raw) => {
    expect(safeReturnUrl(raw)).toBe('/app');
  });

  it('accepts a custom fallback', () => {
    expect(safeReturnUrl('//x', '/entrar')).toBe('/entrar');
  });
});
