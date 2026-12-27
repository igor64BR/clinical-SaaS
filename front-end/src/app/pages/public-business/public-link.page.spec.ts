import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { PublicLinkPage } from './public-link.page';

function mount(slug: string | null) {
  const context = signal(slug ? { organization: { id: 'o', name: 'Sorriso', slug } } : null);
  TestBed.configureTestingModule({
    imports: [PublicLinkPage, translocoTesting()],
    providers: [provideRouter([]), { provide: SessionStore, useValue: { context } }],
  });
  const fixture = TestBed.createComponent(PublicLinkPage);
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

describe('PublicLinkPage', () => {
  it('shows the public link and an inline QR', () => {
    const { el } = mount('sorriso');
    expect(el.querySelector('[data-testid="public-link"]')?.textContent).toBe(
      `${location.origin}/c/sorriso`,
    );
    const img = el.querySelector<HTMLImageElement>('img.qr');
    expect(img?.getAttribute('src')).toMatch(/^data:image\/svg\+xml/);
    expect(img?.alt).toBe('QR code da página pública');
  });

  it('downloads the SVG named after the slug', () => {
    const { fixture } = mount('sorriso');
    const downloads: string[] = [];
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      downloads.push(this.download);
    });
    const create = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:qr');
    vi.useFakeTimers();
    const revoke = vi.spyOn(URL, 'revokeObjectURL').mockReturnValue(undefined);
    fixture.componentInstance.downloadSvg();
    expect(downloads).toEqual(['qr-sorriso.svg']);
    expect(create).toHaveBeenCalledOnce();
    vi.advanceTimersByTime(1000);
    expect(revoke).toHaveBeenCalledWith('blob:qr');
    click.mockRestore();
    create.mockRestore();
    revoke.mockRestore();
    vi.useRealTimers();
  });

  it('shows unavailable without slug', () => {
    const { el } = mount(null);
    expect(el.textContent).toContain('Link indisponível');
    expect(el.querySelector('img.qr')).toBeNull();
  });
});
