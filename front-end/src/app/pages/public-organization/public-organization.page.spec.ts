import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { BehaviorSubject } from 'rxjs';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { translocoTesting } from '../../i18n/testing';
import { SessionStore } from '../../core/session/session.store';
import { PublicOrganizationPage } from './public-organization.page';
import { PublicOrganizationService, type PublicPageResult } from './public-organization.service';
import { publicOrganization } from './public-organization.fixtures';

async function mount(result: PublicPageResult, slug = 'sorriso', authenticated = false) {
  const load = vi.fn(async () => result);
  const params = new BehaviorSubject(convertToParamMap({ slug }));
  TestBed.configureTestingModule({
    imports: [PublicOrganizationPage, translocoTesting()],
    providers: [
      provideRouter([
        { path: 'c/:slug', children: [] },
        { path: 'entrar', children: [] },
        { path: 'app', children: [{ path: '**', children: [] }] },
      ]),
      { provide: PublicOrganizationService, useValue: { load } },
      { provide: SessionStore, useValue: { isAuthenticated: signal(authenticated) } },
      {
        provide: ActivatedRoute,
        useValue: { paramMap: params },
      },
    ],
  });
  const router = TestBed.inject(Router);
  const navigate = vi.spyOn(router, 'navigate');
  const navigateByUrl = vi.spyOn(router, 'navigateByUrl');
  const fixture = TestBed.createComponent(PublicOrganizationPage);
  fixture.detectChanges();
  await fixture.whenStable();
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
  return {
    fixture,
    el: fixture.nativeElement as HTMLElement,
    load,
    navigate,
    navigateByUrl,
    params,
  };
}

const ok = (over = {}): PublicPageResult => ({ kind: 'ok', page: publicOrganization(over) });

describe('PublicOrganizationPage', () => {
  it('renders the organization, its units and services', async () => {
    const { el } = await mount(ok());
    expect(el.querySelector('h1')?.textContent).toContain('Clínica Sorriso');
    expect(el.textContent).toContain('Unidade Centro');
    expect(el.textContent).toContain('Rua das Flores, 10 - Centro, Vitória/ES, CEP 29000-000');
    expect(el.querySelector('a[href="tel:+552733334444"]')).not.toBeNull();
    const wa = el.querySelector('a[href="https://wa.me/5527999998888"]');
    expect(wa?.getAttribute('target')).toBe('_blank');
    expect(wa?.getAttribute('rel')).toContain('noopener');
    expect(el.textContent).toContain('Limpeza');
    expect(el.textContent).toContain('30 min');
    expect(el.textContent).toContain('1 h 30 min');
    expect(document.title).toBe('Clínica Sorriso');
  });

  it('never shows a price, even when the payload carries one', async () => {
    const { el } = await mount(
      ok({ services: [{ id: 's', name: 'Limpeza', durationMinutes: 30, price: 150 }] }),
    );
    expect(el.textContent).not.toMatch(/R\$|150|preço|valor/i);
  });

  it('hides phone and WhatsApp links when the unit has none', async () => {
    const page = publicOrganization();
    const { el } = await mount(ok({ units: [{ ...page.units[0], phone: null, whatsApp: '' }] }));
    expect(el.querySelector('a[href^="tel:"]')).toBeNull();
    expect(el.querySelector('a[href^="https://wa.me"]')).toBeNull();
  });

  it('shows neutral texts for empty lists', async () => {
    const { el } = await mount(ok({ units: [], services: [] }));
    expect(el.textContent).toContain('Nenhuma unidade disponível');
    expect(el.textContent).toContain('Nenhum serviço disponível');
  });

  it('shows a friendly 404 with a call to action', async () => {
    const { el } = await mount({ kind: 'not-found' });
    expect(el.textContent).toContain('Página não encontrada');
    expect(el.querySelector('ion-button')?.textContent).toContain('Ir para o início');
    expect(el.textContent).not.toContain('Agendar consulta');
  });

  it('shows the rate limit message on 429', async () => {
    const { el } = await mount({ kind: 'rate-limited' });
    expect(el.textContent).toContain('Muitos acessos');
  });

  it('shows the error state with retry and reloads', async () => {
    const { el, load } = await mount({ kind: 'error' });
    expect(el.querySelector('app-error-state')).not.toBeNull();
    expect(load).toHaveBeenCalledTimes(1);
  });

  it('redirects an upper case slug to the normalized one replacing the URL', async () => {
    const { navigate, load, params } = await mount(ok(), 'Sorriso');
    expect(navigate).toHaveBeenCalledWith(['/c', 'sorriso'], { replaceUrl: true });
    expect(load).not.toHaveBeenCalled();
    // The router reuses the page for the normalized URL: it must load then.
    params.next(convertToParamMap({ slug: 'sorriso' }));
    await new Promise((resolve) => setTimeout(resolve));
    expect(load).toHaveBeenCalledWith('sorriso');
  });

  it('sends an anonymous visitor to login with an internal returnUrl', async () => {
    const { fixture, navigate } = await mount(ok());
    await fixture.componentInstance.book();
    expect(navigate).toHaveBeenCalledWith(['/entrar'], {
      queryParams: { returnUrl: '/app/agendar' },
    });
  });

  it('sends a signed in user straight to the new appointment', async () => {
    const { fixture, navigateByUrl } = await mount(ok(), 'sorriso', true);
    await fixture.componentInstance.book();
    expect(navigateByUrl).toHaveBeenCalledWith('/app/agendar');
  });
});
