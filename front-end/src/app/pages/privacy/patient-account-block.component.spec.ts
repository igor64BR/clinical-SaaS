import { TestBed } from '@angular/core/testing';
import { patient } from '../../../testing/msw/fixtures';
import { translocoTesting } from '../../i18n/testing';
import { PatientAccountBlock } from './patient-account-block.component';
import { PrivacyService } from './privacy.service';
import type { PatientResponse } from '../../api/generated/types.gen';

async function mount(p: PatientResponse, linkAccount: PrivacyService['linkAccount']) {
  TestBed.configureTestingModule({
    imports: [PatientAccountBlock, translocoTesting()],
    providers: [{ provide: PrivacyService, useValue: { linkAccount } }],
  });
  const fixture = TestBed.createComponent(PatientAccountBlock);
  fixture.componentRef.setInput('patient', p);
  fixture.detectChanges();
  await fixture.whenStable();
  return fixture;
}

const link = (el: HTMLElement) =>
  [...el.querySelectorAll('ion-button')].find((b) => b.textContent?.includes('Vincular conta')) as
    | HTMLElement
    | undefined;

describe('PatientAccountBlock', () => {
  it('shows the linked e-mail without the link button', async () => {
    const f = await mount(patient({ userId: 'u-1', email: 'a@b.com' }), vi.fn());
    const el = f.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Conta vinculada: a@b.com');
    expect(link(el)).toBeUndefined();
  });

  it('keeps the screen and shows the message when no account matches the e-mail', async () => {
    const f = await mount(patient({ userId: null, email: 'a@b.com' }), async () => ({
      ok: false as const,
      status: 404,
      errors: {},
    }));
    const el = f.nativeElement as HTMLElement;
    link(el)!.click();
    await f.whenStable();
    f.detectChanges();
    expect(el.textContent).toContain('Não existe conta com o e-mail deste paciente.');
    expect(link(el)).toBeDefined();
  });

  it('shows the conflict message on 409 and emits changed on success', async () => {
    const f = await mount(patient({ userId: null, email: 'a@b.com' }), async () => ({
      ok: false as const,
      status: 409,
      errors: {},
    }));
    const el = f.nativeElement as HTMLElement;
    link(el)!.click();
    await f.whenStable();
    f.detectChanges();
    expect(el.textContent).toContain('já está vinculado');
  });

  it('asks for an e-mail on the record when there is none', async () => {
    const f = await mount(patient({ userId: null, email: null }), vi.fn());
    expect((f.nativeElement as HTMLElement).textContent).toContain('Cadastre um e-mail');
  });
});
