import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import { AppSkeletonList } from './skeleton-list.component';

function render(inputs: Record<string, unknown> = {}) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(AppSkeletonList);
  for (const [key, value] of Object.entries(inputs)) {
    fixture.componentRef.setInput(key, value);
  }
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('AppSkeletonList', () => {
  it('renders 5 rows by default', () => {
    expect(render().querySelectorAll('[data-skeleton-row]')).toHaveLength(5);
  });

  it('renders the requested number of rows', () => {
    expect(render({ rows: 3 }).querySelectorAll('[data-skeleton-row]')).toHaveLength(3);
  });

  it('is static: no animated skeleton text', () => {
    const texts = render().querySelectorAll('ion-skeleton-text');
    expect(texts.length).toBeGreaterThan(0);
    texts.forEach((t) => expect(t.getAttribute('animated')).not.toBe('true'));
    texts.forEach((t) => expect((t as HTMLElement & { animated?: boolean }).animated).toBeFalsy());
  });

  it('is a busy status region with the translated label', () => {
    const region = render().querySelector('[role="status"]');
    expect(region?.getAttribute('aria-busy')).toBe('true');
    expect(region?.getAttribute('aria-label')).toBe('Carregando');
  });
});
