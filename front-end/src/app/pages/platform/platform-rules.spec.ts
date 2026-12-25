import {
  auditActionKey,
  auditRange,
  formatCnpj,
  isValidCnpj,
  isValidReason,
  isValidSlug,
  pickAuditItem,
  sanitizeFreeText,
  shortId,
  slugify,
} from './platform-rules';

describe('CNPJ', () => {
  it('masks progressively as 00.000.000/0000-00', () => {
    expect(formatCnpj('11')).toBe('11');
    expect(formatCnpj('112223')).toBe('11.222.3');
    expect(formatCnpj('11222333000181')).toBe('11.222.333/0001-81');
    expect(formatCnpj('11.222.333/0001-81999')).toBe('11.222.333/0001-81');
  });

  it('accepts a CNPJ with correct check digits, masked or not', () => {
    expect(isValidCnpj('11222333000181')).toBe(true);
    expect(isValidCnpj('11.444.777/0001-61')).toBe(true);
  });

  it('rejects wrong digits, wrong length and repeated digits', () => {
    expect(isValidCnpj('11222333000182')).toBe(false);
    expect(isValidCnpj('1122233300018')).toBe(false);
    expect(isValidCnpj('00000000000000')).toBe(false);
    expect(isValidCnpj('')).toBe(false);
  });
});

describe('slug', () => {
  it('suggests a slug from the name without accents or symbols', () => {
    expect(slugify('Clínica Sorriso & Saúde Ltda.')).toBe('clinica-sorriso-saude-ltda');
    expect(slugify('  Odonto   Vida  ')).toBe('odonto-vida');
  });

  it('caps the suggestion at 60 chars without a trailing hyphen', () => {
    const slug = slugify('a'.repeat(59) + ' bbb');
    expect(slug.length).toBeLessThanOrEqual(60);
    expect(slug.endsWith('-')).toBe(false);
  });

  it('validates a-z0-9 and single hyphens, 3 to 60 chars', () => {
    expect(isValidSlug('odonto-vida')).toBe(true);
    expect(isValidSlug('ab')).toBe(false);
    expect(isValidSlug('Odonto')).toBe(false);
    expect(isValidSlug('a--b')).toBe(false);
    expect(isValidSlug('-ab')).toBe(false);
    expect(isValidSlug('a'.repeat(61))).toBe(false);
  });
});

describe('reason', () => {
  it('needs 10 to 500 chars after trim', () => {
    expect(isValidReason('curto')).toBe(false);
    expect(isValidReason('   123456789   ')).toBe(false);
    expect(isValidReason('1234567890')).toBe(true);
    expect(isValidReason('x'.repeat(501))).toBe(false);
  });
});

describe('audit helpers', () => {
  it('maps method + route to a readable action key, ignoring the id token', () => {
    expect(auditActionKey('platform', 'POST /api/platform/organizations/{id:guid}/suspend')).toBe(
      'platformAudit.actions.suspend',
    );
    expect(auditActionKey('platform', 'POST /api/platform/organizations/{id}/reactivate')).toBe(
      'platformAudit.actions.reactivate',
    );
    expect(auditActionKey('platform', 'POST /api/platform/organizations/{id:guid}/support')).toBe(
      'platformAudit.actions.support',
    );
    expect(auditActionKey('platform', 'POST /api/platform/organizations')).toBe(
      'platformAudit.actions.create',
    );
    expect(auditActionKey('platform', 'GET /api/platform/organizations/{id:guid}')).toBe(
      'platformAudit.actions.viewOrganization',
    );
    expect(auditActionKey('platform', 'GET /api/platform/audit')).toBe(
      'platformAudit.actions.viewAudit',
    );
  });

  it('uses the denied key for denied events and a fallback for unknown actions', () => {
    expect(auditActionKey('denied', 'patients.read')).toBe('platformAudit.actions.denied');
    expect(auditActionKey('platform', 'DELETE /nope')).toBe('platformAudit.actions.unknown');
  });

  it('shortens an actor id to 8 chars', () => {
    expect(shortId('0198a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b')).toBe('0198a1b2');
  });

  it('turns an inclusive day range into from (start) and to (start of next day, exclusive)', () => {
    const range = auditRange('2026-03-10', '2026-03-12');
    expect(new Date(range.from!).getTime()).toBe(new Date(2026, 2, 10).getTime());
    expect(new Date(range.to!).getTime()).toBe(new Date(2026, 2, 13).getTime());
    expect(auditRange(null, null)).toEqual({ from: undefined, to: undefined });
  });
});

describe('sanitizeFreeText', () => {
  it('masks CPF, e-mail, phone and long identifiers but keeps the prose', () => {
    expect(
      sanitizeFreeText('CPF 123.456.789-09, tel (27) 99876-5432, prontuário 4471823, a@b.com'),
    ).toBe('CPF •••, tel •••, prontuário •••, •••');
    expect(sanitizeFreeText('Inadimplência há 60 dias')).toBe('Inadimplência há 60 dias');
    expect(sanitizeFreeText(null)).toBe('');
  });

  it('drops payload keys outside the contract', () => {
    const raw = { id: 'e', patientName: 'X' } as unknown as Parameters<typeof pickAuditItem>[0];
    expect(Object.keys(pickAuditItem(raw))).not.toContain('patientName');
  });
});
