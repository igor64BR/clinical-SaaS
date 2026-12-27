import { describe, expect, it } from 'vitest';
import { safeReturnUrl } from './safe-return-url';

describe('safeReturnUrl', () => {
  it('keeps in-app paths', () => {
    expect(safeReturnUrl('/app/agendar')).toBe('/app/agendar');
  });

  it.each([null, undefined, '', '//evil.com', 'https://evil.com', '/entrar', '/app//x', '/app\\x'])(
    'falls back to /app for %s',
    (value) => {
      expect(safeReturnUrl(value)).toBe('/app');
    },
  );
});
