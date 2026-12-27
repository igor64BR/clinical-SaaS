import type { PublicUnitResponse } from '../../api/generated/types.gen';
import {
  formatAddress,
  formatPhone,
  publicUrl,
  qrMatrix,
  qrSvg,
  telLink,
  whatsAppLink,
} from './public-business-rules';

const unit: PublicUnitResponse = {
  id: 'u-1',
  name: 'Centro',
  street: 'Rua Sete',
  number: '120',
  complement: 'Sala 3',
  district: 'Centro',
  city: 'Vitória',
  state: 'ES',
  cep: '29010000',
  phone: '2733334444',
  whatsApp: '27999998888',
};

describe('public business rules', () => {
  it('builds the short public url without double slash', () => {
    expect(publicUrl('https://app.test/', 'sorriso')).toBe('https://app.test/c/sorriso');
  });

  it('formats the address with complement and masked CEP', () => {
    expect(formatAddress(unit)).toBe('Rua Sete, 120, Sala 3 - Centro, Vitória/ES, CEP 29010-000');
  });

  it('skips an empty complement', () => {
    expect(formatAddress({ ...unit, complement: null })).toBe(
      'Rua Sete, 120 - Centro, Vitória/ES, CEP 29010-000',
    );
  });

  it('adds +55 to national numbers in links', () => {
    expect(telLink('(27) 3333-4444')).toBe('tel:+552733334444');
    expect(whatsAppLink('+55 27 99999-8888')).toBe('https://wa.me/5527999998888');
  });

  it('masks national phones and keeps foreign ones', () => {
    expect(formatPhone('27999998888')).toBe('(27) 99999-8888');
    expect(formatPhone('+1 415 555 0100')).toBe('+1 415 555 0100');
  });

  it('generates a square QR matrix and an svg with quiet zone', () => {
    const matrix = qrMatrix('https://app.test/c/sorriso');
    expect(matrix.length).toBeGreaterThanOrEqual(21);
    expect(matrix.every((row) => row.length === matrix.length)).toBe(true);
    // Finder pattern corner is dark.
    expect(matrix[0][0]).toBe(true);
    const size = matrix.length + 8;
    const svg = qrSvg(matrix);
    expect(svg).toContain(`viewBox="0 0 ${size} ${size}"`);
    expect(svg).toContain('M4 4h1v1h-1z');
  });
});
