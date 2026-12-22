import {
  ageOn,
  displayName,
  formatBirthDate,
  formatMobile,
  isMinorBirth,
  isValidBirthDate,
  isValidCpf,
  isValidMobile,
  mobileToInput,
  telHref,
  whatsAppHref,
} from './patient-rules';

const today = new Date(2026, 5, 15); // 2026-06-15

describe('patient rules', () => {
  it('computes age around the birthday', () => {
    expect(ageOn('2008-06-15', today)).toBe(18);
    expect(ageOn('2008-06-16', today)).toBe(17);
    expect(ageOn('invalid', today)).toBeNull();
  });

  it('flags under 18 as minor', () => {
    expect(isMinorBirth('2008-06-16', today)).toBe(true);
    expect(isMinorBirth('2008-06-15', today)).toBe(false);
    expect(isMinorBirth('', today)).toBe(false);
  });

  it('validates birth date like the back end', () => {
    expect(isValidBirthDate('2026-06-15', today)).toBe(true);
    expect(isValidBirthDate('2026-06-16', today)).toBe(false);
    expect(isValidBirthDate('1899-12-31', today)).toBe(false);
    expect(isValidBirthDate('2026-02-31', today)).toBe(false);
  });

  it('validates CPF check digits, with or without mask', () => {
    expect(isValidCpf('529.982.247-25')).toBe(true);
    expect(isValidCpf('52998224725')).toBe(true);
    expect(isValidCpf('52998224726')).toBe(false);
    expect(isValidCpf('111.111.111-11')).toBe(false);
  });

  it('validates mobile numbers', () => {
    expect(isValidMobile('(11) 91234-5678')).toBe(true);
    expect(isValidMobile('1134567890')).toBe(true);
    expect(isValidMobile('+351912345678')).toBe(true);
    expect(isValidMobile('123')).toBe(false);
    expect(isValidMobile('abc')).toBe(false);
  });

  it('prefers the social name for display', () => {
    expect(displayName({ fullName: 'Maria Souza', socialName: 'Mário' })).toBe('Mário');
    expect(displayName({ fullName: 'Maria Souza', socialName: ' ' })).toBe('Maria Souza');
  });

  it('formats dates, phones and links', () => {
    expect(formatBirthDate('2014-05-03')).toBe('03/05/2014');
    expect(formatMobile('+5511912345678')).toBe('(11) 91234-5678');
    expect(mobileToInput('+351912345678')).toBe('+351912345678');
    expect(mobileToInput('+5511912345678')).toBe('(11) 91234-5678');
    expect(telHref('+5511912345678')).toBe('tel:+5511912345678');
    expect(whatsAppHref('+5511912345678')).toBe('https://wa.me/5511912345678');
  });
});
