import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { patient } from '../../../testing/msw/fixtures';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { PatientDetailPage } from './patient-detail.page';
import { PatientsService } from './patients.service';

async function mount(permissions: string[]) {
  TestBed.configureTestingModule({
    imports: [PatientDetailPage, translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: SessionStore, useValue: { permissions: signal(new Set(permissions)) } },
      {
        provide: PatientsService,
        useValue: { version: signal(0), get: async () => ({ ok: true, data: patient() }) },
      },
    ],
  });
  const fixture = TestBed.createComponent(PatientDetailPage);
  fixture.componentRef.setInput('id', 'p-1');
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

async function render(permissions: string[]) {
  const el = await mount(permissions);
  return [...el.querySelectorAll<HTMLElement>('.edit')].map((e) => ({
    tag: e.tagName,
    href: e.getAttribute('href'),
  }));
}

describe('PatientDetailPage pencils by permission', () => {
  it('shows no pencil without permissions', async () => {
    expect(await render([])).toEqual([]);
  });

  it('write gives the birth and mobile pencils, each focusing its field, but not the CPF one', async () => {
    const pencils = await render(['patients.write']);
    expect(pencils.map((p) => p.tag)).toEqual(['A', 'A']);
    expect(pencils[0].href).toContain('focus=birthDate');
    expect(pencils[1].href).toContain('focus=mobile');
  });

  it('change-document alone gives only the CPF pencil', async () => {
    const pencils = await render(['patients.change-document']);
    expect(pencils.map((p) => p.tag)).toEqual(['BUTTON']);
  });

  it('both permissions give the three pencils', async () => {
    expect(await render(['patients.write', 'patients.change-document'])).toHaveLength(3);
  });

  it('shows the medical record button only with medical-records.read', async () => {
    expect((await mount(['patients.write'])).querySelector('.record-button')).toBeNull();
    TestBed.resetTestingModule();
    const button = (await mount(['medical-records.read'])).querySelector('.record-button');
    expect(button?.textContent).toContain('Prontuário');
    expect(button?.getAttribute('href')).toContain('/prontuario');
  });

  it('shows the dentistry button only with dentistry.read', async () => {
    const label = (el: HTMLElement) =>
      [...el.querySelectorAll('.record-button')].map((b) => b.getAttribute('href'));
    expect(label(await mount(['medical-records.read']))).not.toContain('/app/pacientes/p-1/odonto');
    TestBed.resetTestingModule();
    expect(label(await mount(['dentistry.read']))).toEqual(['/app/pacientes/p-1/odonto']);
  });
});
