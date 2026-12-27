import {
  formatAddress,
  formatCep,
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
    expect(formatAddress(base)).toBe('Rua das Flores, 10 - Centro, Vitória/ES');
    expect(formatCep('29000000')).toBe('29000-000');
    expect(formatAddress({ ...base, complement: 'Sala 2' })).toBe(
      'Rua das Flores, 10, Sala 2 - Centro, Vitória/ES',
    );
  });

  it.each([
    [30, 'duration.minutes', 0, 30],
    ['45', 'duration.minutes', 0, 45],
    [60, 'duration.hours', 1, 0],
    [90, 'duration.hoursMinutes', 1, 30],
    [125, 'duration.hoursMinutes', 2, 5],
  ])('maps %s minutes to %s', (minutes, key, h, m) => {
    expect(formatDuration(minutes)).toEqual({ key, params: { h, m } });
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
