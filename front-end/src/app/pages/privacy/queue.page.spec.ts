import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { privacyRequest } from '../../../testing/msw/privacy';
import { translocoTesting } from '../../i18n/testing';
import { PrivacyService } from './privacy.service';
import { PrivacyQueuePage } from './queue.page';

async function mount(queue: PrivacyService['queue']) {
  TestBed.configureTestingModule({
    imports: [PrivacyQueuePage, translocoTesting()],
    providers: [provideRouter([]), { provide: PrivacyService, useValue: { queue } }],
  });
  const fixture = TestBed.createComponent(PrivacyQueuePage);
  fixture.detectChanges();
  await fixture.whenStable();
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
  return { el: fixture.nativeElement as HTMLElement, fixture };
}

describe('PrivacyQueuePage', () => {
  it('lists open requests as cards with the patient and highlights an overdue deadline', async () => {
    const queue = vi.fn(async () => ({
      ok: true as const,
      data: {
        page: 1,
        pageSize: 20,
        total: 1,
        items: [privacyRequest({ dueAt: '2020-01-01T00:00:00Z' })],
      },
    }));
    const { el } = await mount(queue);
    expect(queue).toHaveBeenCalledWith('open', 1);
    expect(el.querySelector('app-privacy-request-card')?.textContent).toContain('Ana Paula Souza');
    expect(el.querySelector('.due--overdue')?.textContent).toContain('Prazo vencido');
  });

  it('reloads with the chosen status filter', async () => {
    const queue = vi.fn(async () => ({
      ok: true as const,
      data: { page: 1, pageSize: 20, total: 0, items: [] },
    }));
    const { el, fixture } = await mount(queue);
    (el.querySelector('[data-value="rejected"]') as HTMLElement).click();
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    expect(queue).toHaveBeenLastCalledWith('rejected', 1);
    expect(el.textContent).toContain('Nenhum pedido aqui');
  });

  it('shows no permission on 403', async () => {
    const { el } = await mount(async () => ({ ok: false as const, status: 403, errors: {} }));
    expect(el.textContent).toContain('Sem acesso');
  });
});
