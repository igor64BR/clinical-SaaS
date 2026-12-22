import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { patient } from '../../../testing/msw/fixtures';
import { PatientDetailPage } from './patient-detail.page';

function create(): PatientDetailPage {
  TestBed.configureTestingModule({
    imports: [
      TranslocoTestingModule.forRoot({
        langs: { 'pt-BR': {} },
        translocoConfig: { defaultLang: 'pt-BR' },
      }),
    ],
  });
  return TestBed.runInInjectionContext(() => Object.create(PatientDetailPage.prototype));
}

const guardian = (status: string) => ({
  guardianPatientId: 'g-1',
  guardianName: 'Pai',
  status,
  verifiedAt: null,
});

describe('PatientDetailPage rules', () => {
  it('never offers to remove the last guardian of a minor', () => {
    const page = create();
    expect(
      page.canRemove(patient({ isMinor: true, guardians: [guardian('pending_document')] })),
    ).toBe(false);
    expect(
      page.canRemove(
        patient({ isMinor: true, guardians: [guardian('verified'), guardian('verified')] }),
      ),
    ).toBe(true);
    expect(page.canRemove(patient({ isMinor: false, guardians: [guardian('verified')] }))).toBe(
      true,
    );
  });

  it('knows a pending guardian', () => {
    const page = create();
    expect(page.isPending(guardian('pending_document'))).toBe(true);
    expect(page.isPending(guardian('verified'))).toBe(false);
  });

  it('builds call and WhatsApp links without prefilled text', () => {
    const page = create();
    expect(page.tel(patient())).toBe('tel:+5511912345678');
    expect(page.whatsApp(patient())).toBe('https://wa.me/5511912345678');
  });

  it('joins the address in one line', () => {
    const page = create();
    const address = {
      cep: '01001-000',
      street: 'Rua A',
      number: '10',
      complement: null,
      district: 'Centro',
      city: 'São Paulo',
      state: 'SP',
    };
    expect(page.address(patient({ address }))).toBe(
      'Rua A, 10 · Centro · São Paulo/SP · 01001-000',
    );
    expect(page.address(patient())).toBe('');
  });

  it('shows a guardian as a list entry without birth date', () => {
    const page = create();
    expect(page.entry(guardian('pending_document'))).toEqual({
      id: 'g-1',
      fullName: 'Pai',
      socialName: null,
      birthDate: null,
    });
  });
});
