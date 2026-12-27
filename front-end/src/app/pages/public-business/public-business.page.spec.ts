import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { PublicOrganizationPageResponse } from '../../api/generated/types.gen';
import { translocoTesting } from '../../i18n/testing';
import { PublicBusinessPage } from './public-business.page';
import { PublicBusinessService, type PublicPageResult } from './public-business.service';

const page: PublicOrganizationPageResponse = {
  name: 'Sorriso Vitória',
  slug: 'sorriso',
  units: [
    {
      id: 'u-1',
      name: 'Centro',
      street: 'Rua Sete',
      number: '120',
      complement: null,
      district: 'Centro',
      city: 'Vitória',
      state: 'ES',
      cep: '29010000',
      phone: '2733334444',
      whatsApp: '27999998888',
    },
  ],
  services: [{ id: 's-1', name: 'Limpeza', durationMinutes: 30 }],
};

async function mount(load: (slug: string) => Promise<PublicPageResult>) {
  TestBed.configureTestingModule({
    imports: [PublicBusinessPage, translocoTesting()],
    providers: [provideRouter([]), { provide: PublicBusinessService, useValue: { load } }],
  });
  const fixture = TestBed.createComponent(PublicBusinessPage);
  fixture.componentRef.setInput('slug', 'sorriso');
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('PublicBusinessPage', () => {
  it('shows name, unit contacts and services without price', async () => {
    const load = vi.fn(async () => ({ kind: 'ok', page }) as PublicPageResult);
    const el = await mount(load);
    expect(load).toHaveBeenCalledWith('sorriso');
    expect(el.querySelector('h1')?.textContent).toContain('Sorriso Vitória');
    expect(el.textContent).toContain('Rua Sete, 120 - Centro, Vitória/ES, CEP 29010-000');
    expect(el.querySelector('a[href="tel:+552733334444"]')).not.toBeNull();
    expect(el.querySelector('a[href="https://wa.me/5527999998888"]')).not.toBeNull();
    expect(el.textContent).toContain('Limpeza');
    expect(el.textContent).toContain('30 min');
    expect(el.textContent).not.toContain('R$');
  });

  it('book button goes to the new appointment screen', async () => {
    const el = await mount(async () => ({ kind: 'ok', page }));
    const book = el.querySelector('ion-button[routerLink="/app/agendar"]');
    expect(book?.textContent).toContain('Agendar consulta');
  });

  it('shows a friendly not found', async () => {
    const el = await mount(async () => ({ kind: 'not-found' }));
    expect(el.textContent).toContain('Clínica não encontrada');
    expect(el.querySelector('h1.app-page__title')).toBeNull();
  });

  it('shows the error state on failure', async () => {
    const load = vi
      .fn<(slug: string) => Promise<PublicPageResult>>()
      .mockResolvedValueOnce({ kind: 'failed' })
      .mockResolvedValueOnce({ kind: 'ok', page });
    const el = await mount(load);
    expect(el.textContent).toContain('Não foi possível carregar a página');
  });
});
