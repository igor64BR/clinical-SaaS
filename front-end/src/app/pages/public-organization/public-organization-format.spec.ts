import {
  formatAddress,
  formatDuration,
  normalizeSlug,
  telLink,
  whatsAppLink,
} from './public-organization-format';

describe('public organization format', () => {
  it('normalizes the slug to trimmed lower case', () => {
    expect(normalizeSlug('  Clinica-Sorriso ')).toBe('clinica-sorriso');
  });

  it('formats the address with optional complement and masked CEP', () => {
    const base = {
      street: 'Rua das Flores',
      number: '10',
      complement: null,
      district: 'Centro',
      city: 'Vitória',
      state: 'ES',
      cep: '29000000',
    };
    expect(formatAddress(base)).toBe('Rua das Flores, 10 - Centro, Vitória/ES, CEP 29000-000');
    expect(formatAddress({ ...base, complement: 'Sala 2' })).toBe(
      'Rua das Flores, 10, Sala 2 - Centro, Vitória/ES, CEP 29000-000',
    );
  });

  it.each([
    [30, '30 min'],
    ['45', '45 min'],
    [60, '1 h'],
    [90, '1 h 30 min'],
    [125, '2 h 5 min'],
  ])('formats %s minutes as %s', (minutes, label) => {
    expect(formatDuration(minutes)).toBe(label);
  });

  it('builds tel: and wa.me links from digits only', () => {
    expect(telLink('(27) 3333-4444')).toBe('tel:+552733334444');
    expect(whatsAppLink('(27) 99999-8888')).toBe('https://wa.me/5527999998888');
  });

  it('keeps a number that already has the country code', () => {
    expect(whatsAppLink('+55 27 99999-8888')).toBe('https://wa.me/5527999998888');
  });

  it.each([null, '', '123', 'abc'])('hides invalid number %s', (raw) => {
    expect(telLink(raw)).toBeNull();
    expect(whatsAppLink(raw)).toBeNull();
  });
});
