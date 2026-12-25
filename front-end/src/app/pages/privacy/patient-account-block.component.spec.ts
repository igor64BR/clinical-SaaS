import { TestBed } from '@angular/core/testing';
import { patient } from '../../../testing/msw/fixtures';
import { translocoTesting } from '../../i18n/testing';
import { PatientAccountBlock } from './patient-account-block.component';
import { PrivacyService } from './privacy.service';

async function mount(openForPatient: PrivacyService['openForPatient']) {
  TestBed.configureTestingModule({
    imports: [PatientAccountBlock, translocoTesting()],
    providers: [{ provide: PrivacyService, useValue: { openForPatient } }],
  });
  const fixture = TestBed.createComponent(PatientAccountBlock);
  fixture.componentRef.setInput('patient', patient({ id: 'p-1' }));
  fixture.detectChanges();
  await fixture.whenStable();
  return fixture;
}

describe('PatientAccountBlock (desk request)', () => {
  it('offers one button per request type and no account-link action', async () => {
    const f = await mount(vi.fn());
    const el = f.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Pedido no balcão');
    expect(el.querySelectorAll('ion-button').length).toBe(3);
    expect(el.textContent).not.toContain('Vincular conta');
  });

  it('registers the request for the patient and confirms', async () => {
    const open = vi.fn(async () => ({ ok: true as const, data: {} as never }));
    const f = await mount(open);
    const c = f.componentInstance as unknown as {
      dialog: { set(v: string): void };
      register(d: string): Promise<void>;
    };
    c.dialog.set('erasure');
    await c.register('');
    f.detectChanges();
    expect(open).toHaveBeenCalledWith('p-1', 'erasure', '');
    expect((f.nativeElement as HTMLElement).textContent).toContain('Pedido registrado');
  });
});
