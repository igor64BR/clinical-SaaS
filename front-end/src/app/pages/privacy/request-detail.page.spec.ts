import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { privacyRequest } from '../../../testing/msw/privacy';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import type { PrivacyRequestResponse } from '../../api/generated/types.gen';
import { PrivacyService } from './privacy.service';
import { PrivacyRequestDetailPage } from './request-detail.page';

async function mount(request: PrivacyRequestResponse, permissions: string[]) {
  TestBed.configureTestingModule({
    imports: [PrivacyRequestDetailPage, translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: SessionStore, useValue: { permissions: signal(new Set(permissions)) } },
      { provide: PrivacyService, useValue: { find: async () => request } },
    ],
  });
  const fixture = TestBed.createComponent(PrivacyRequestDetailPage);
  fixture.componentRef.setInput('id', request.id);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('PrivacyRequestDetailPage', () => {
  const erasure = privacyRequest({ type: 'erasure' });

  it('shows Anonimizar titular to the admin only (privacy.erase)', async () => {
    const admin = await mount(erasure, ['privacy-requests.manage', 'privacy.erase']);
    expect(admin.querySelector('[data-testid="erase-button"]')).not.toBeNull();
    TestBed.resetTestingModule();
    const secretary = await mount(erasure, ['privacy-requests.manage']);
    expect(secretary.querySelector('[data-testid="erase-button"]')).toBeNull();
    expect(secretary.textContent).toContain('Recusar pedido');
  });

  it('offers resolve and reject for a correction, and no action once closed', async () => {
    const open = await mount(privacyRequest(), ['privacy-requests.manage']);
    expect(open.textContent).toContain('Concluir pedido');
    TestBed.resetTestingModule();
    const closed = await mount(privacyRequest({ status: 'done' }), ['privacy-requests.manage']);
    expect(closed.textContent).not.toContain('Concluir pedido');
  });

  it('puts Recusar before Concluir in the action bar and Abrir ficha as a card link', async () => {
    const el = await mount(privacyRequest(), ['privacy-requests.manage']);
    const buttons = [...el.querySelectorAll('app-action-bar ion-button')].map((b) =>
      b.textContent?.trim(),
    );
    expect(buttons).toEqual(['Recusar pedido', 'Concluir pedido']);
    const link = el.querySelector('app-privacy-request-card a.record-link');
    expect(link?.textContent).toContain('Abrir ficha do paciente');
  });

  it('tells the staff the export content is not shown', async () => {
    const el = await mount(privacyRequest({ type: 'export' }), ['privacy-requests.manage']);
    expect(el.textContent).toContain('só o status');
  });
});
