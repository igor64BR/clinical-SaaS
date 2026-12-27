import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  provideRouter,
  Route,
  Router,
  RouterStateSnapshot,
  Routes,
  UrlTree,
} from '@angular/router';
import { signal } from '@angular/core';
import { routes } from '../../app.routes';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { PublicLinkPage } from './public-link.page';
import { QrCodeService } from './qr-code.service';

const qr = {
  svg: vi.fn(async () => '<svg xmlns="http://www.w3.org/2000/svg"></svg>'),
  png: vi.fn(async () => new Blob(['png'], { type: 'image/png' })),
};

async function mount(slug: string | null) {
  const context = signal(slug ? { organization: { id: 'o', name: 'Sorriso', slug } } : null);
  TestBed.configureTestingModule({
    imports: [PublicLinkPage, translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: SessionStore, useValue: { context } },
      { provide: QrCodeService, useValue: qr },
    ],
  });
  const fixture = TestBed.createComponent(PublicLinkPage);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

function captureDownloads() {
  const names: string[] = [];
  const blobs: Blob[] = [];
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
    this: HTMLAnchorElement,
  ) {
    names.push(this.download);
  });
  vi.spyOn(URL, 'createObjectURL').mockImplementation((b) => {
    blobs.push(b as Blob);
    return 'blob:qr';
  });
  vi.spyOn(URL, 'revokeObjectURL').mockReturnValue(undefined);
  return { names, blobs };
}

describe('PublicLinkPage', () => {
  afterEach(() => vi.restoreAllMocks());

  it('shows the full public link built from origin and slug', async () => {
    const { el } = await mount('Sorriso');
    expect(el.querySelector<HTMLTextAreaElement>('[data-testid="public-link"]')?.value).toBe(
      `${location.origin}/c/sorriso`,
    );
  });

  it('shows the QR for the link', async () => {
    const { el } = await mount('sorriso');
    expect(qr.svg).toHaveBeenCalledWith(`${location.origin}/c/sorriso`);
    const img = el.querySelector<HTMLImageElement>('[data-testid="qr"]');
    expect(img?.getAttribute('src')).toMatch(/^data:image\/svg\+xml/);
    expect(img?.alt).toBe('QR code da página pública');
  });

  it('copies the link and gives feedback', async () => {
    const writeText = vi.fn(async () => undefined);
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    const { fixture, el } = await mount('sorriso');
    await fixture.componentInstance.copy(`${location.origin}/c/sorriso`);
    fixture.detectChanges();
    expect(writeText).toHaveBeenCalledWith(`${location.origin}/c/sorriso`);
    expect(el.querySelector('[data-testid="copy-link"]')?.textContent).toContain('Link copiado');
  });

  it('warns when the clipboard fails', async () => {
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText: vi.fn(async () => Promise.reject(new Error('denied'))) },
      configurable: true,
    });
    const { fixture, el } = await mount('sorriso');
    await fixture.componentInstance.copy('x');
    fixture.detectChanges();
    expect(el.textContent).toContain('Não foi possível copiar');
  });

  it('downloads the PNG named after the slug', async () => {
    const { fixture } = await mount('sorriso');
    const { names, blobs } = captureDownloads();
    await fixture.componentInstance.downloadPng();
    expect(qr.png).toHaveBeenCalled();
    expect(names).toEqual(['qr-sorriso.png']);
    expect(blobs[0].type).toBe('image/png');
  });

  it('downloads the SVG named after the slug', async () => {
    const { fixture } = await mount('sorriso');
    const { names, blobs } = captureDownloads();
    await fixture.componentInstance.downloadSvg();
    expect(names).toEqual(['qr-sorriso.svg']);
    expect(blobs[0].type).toBe('image/svg+xml');
  });

  it('shows unavailable without slug', async () => {
    const { el } = await mount(null);
    expect(el.textContent).toContain('Não deu para montar o link');
    expect(el.querySelector('[data-testid="qr"]')).toBeNull();
  });
});

describe('public link route guard', () => {
  function findRoute(list: Routes, path: string): Route | undefined {
    for (const r of list) {
      if (r.path === path) return r;
      const found = r.children && findRoute(r.children, path);
      if (found) return found;
    }
    return undefined;
  }

  function run(permissions: string[]) {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: SessionStore,
          useValue: { hasPermission: (p: string) => permissions.includes(p) },
        },
      ],
    });
    const route = findRoute(routes, 'pagina-publica');
    const guards = (route?.canActivate ?? []) as CanActivateFn[];
    expect(guards.length).toBeGreaterThan(0);
    return TestBed.runInInjectionContext(() =>
      guards.map((g) => g({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot)),
    );
  }

  it('lets the admin in', () => {
    expect(run(['units.manage']).every((r) => r === true)).toBe(true);
  });

  it('sends who cannot manage units to no-permission', () => {
    const result = run([]).find((r) => r !== true);
    expect(result).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/app/sem-permissao');
  });
});
