import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { privacyRequest } from '../../../testing/msw/privacy';
import { translocoTesting } from '../../i18n/testing';
import { PrivacyService } from './privacy.service';
import { ProfilePage } from './profile.page';
import type { PrivacyRequestResponse } from '../../api/generated/types.gen';

async function mount(requests: PrivacyRequestResponse[], extra: Partial<PrivacyService> = {}) {
  TestBed.configureTestingModule({
    imports: [ProfilePage, translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: PrivacyService,
        useValue: { myRequests: async () => ({ ok: true, data: requests }), ...extra },
      },
    ],
  });
  const fixture = TestBed.createComponent(ProfilePage);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

const button = (el: HTMLElement, label: string) =>
  [...el.querySelectorAll('ion-button')].find((b) => b.textContent?.includes(label)) as
    | (HTMLElement & { disabled: boolean })
    | undefined;

describe('ProfilePage privacy section', () => {
  it('shows requests as cards with type, status and deadline', async () => {
    const el = await mount([privacyRequest()]);
    const card = el.querySelector('app-privacy-request-card')!;
    expect(card.textContent).toContain('Correção de dados');
    expect(card.textContent).toContain('Aberto');
    expect(card.textContent).toContain('Prazo');
  });

  it('disables the button of a type that has an open request', async () => {
    const el = await mount([privacyRequest({ type: 'export' })]);
    expect(button(el, 'Exportar meus dados')?.disabled).toBe(true);
    expect(button(el, 'Pedir correção')?.disabled).toBe(false);
    expect(button(el, 'Pedir eliminação')?.disabled).toBe(false);
  });

  it('offers the JSON download with its validity while the file lives', async () => {
    const future = new Date(Date.now() + 5 * 86_400_000).toISOString();
    const el = await mount([
      privacyRequest({ type: 'export', status: 'done', exportId: 'e-1', exportExpiresAt: future }),
    ]);
    expect(button(el, 'Baixar (JSON)')).toBeDefined();
    expect(el.textContent).toContain('Disponível até');
  });

  it('says the file expired and hides the download', async () => {
    const el = await mount([
      privacyRequest({
        type: 'export',
        status: 'done',
        exportId: 'e-1',
        exportExpiresAt: '2020-01-01T00:00:00Z',
      }),
    ]);
    expect(button(el, 'Baixar (JSON)')).toBeUndefined();
    expect(el.textContent).toContain('Arquivo expirado, peça de novo');
  });

  it('shows the empty state and the error state', async () => {
    expect((await mount([])).textContent).toContain('Nenhum pedido ainda');
    TestBed.resetTestingModule();
    const el = await mount([], {
      myRequests: async () => ({ ok: false, status: 500, errors: {} }),
    });
    expect(el.querySelector('app-error-state')).not.toBeNull();
  });
});
