import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import type { InvitationResponse } from '../../api/generated/types.gen';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { InvitationDetailPage } from './invitation-detail.page';
import { InvitationFormPage } from './invitation-form.page';
import { invitationTone } from './invitation-rules';
import { InvitationsPage } from './invitations.page';
import { InvitationsService } from './invitations.service';

const invitation = (over: Partial<InvitationResponse> = {}): InvitationResponse => ({
  id: 'i1',
  email: 'joana@example.com',
  role: 'secretary',
  unitId: 'u1',
  unitName: 'Centro',
  status: 'pending',
  expiresAt: '2027-01-03T00:00:00Z',
  createdAt: '2026-12-27T00:00:00Z',
  ...over,
});

function setup(service: Partial<InvitationsService>, confirmed = true): void {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([{ path: '**', children: [] }]),
      { provide: InvitationsService, useValue: service },
      { provide: ConfirmDialogService, useValue: { confirm: vi.fn(async () => confirmed) } },
      { provide: TranslocoService, useValue: { translate: (k: string) => k } },
    ],
  });
}

const build = <T>(type: new () => T): T => TestBed.runInInjectionContext(() => new type());

describe('invitationTone', () => {
  it('highlights pending and accepted', () => {
    expect(invitationTone('pending')).toBe('warning');
    expect(invitationTone('accepted')).toBe('success');
    expect(invitationTone('revoked')).toBe('neutral');
  });
});

describe('InvitationsPage', () => {
  it('filters by status, pending first', async () => {
    const list = vi.fn(async () => ({
      ok: true as const,
      data: [invitation(), invitation({ id: 'i2', status: 'accepted' })],
    }));
    setup({ list });
    const page = build(InvitationsPage);
    await page.load();
    expect(page.visible().map((i) => i.id)).toEqual(['i1']);
    page.filter.set('accepted');
    expect(page.visible().map((i) => i.id)).toEqual(['i2']);
  });

  it('shows forbidden on 403', async () => {
    setup({ list: vi.fn(async () => ({ ok: false as const, status: 403, errors: {} })) });
    const page = build(InvitationsPage);
    await page.load();
    expect(page.state()).toBe('forbidden');
  });
});

describe('InvitationDetailPage', () => {
  async function open(service: Partial<InvitationsService>, confirmed = true) {
    setup({ find: vi.fn(async () => invitation()), ...service }, confirmed);
    const page = build(InvitationDetailPage);
    (page as unknown as { id: () => string }).id = () => 'i1';
    await page.ngOnInit();
    return page;
  }

  it('opens a found invitation without the created flag', async () => {
    const page = await open({});
    expect(page.failed()).toBe(false);
    expect(page.invitation()?.id).toBe('i1');
    expect(page.message()).toBeNull();
  });

  it('resends and shows the new expiry', async () => {
    const renewed = invitation({ expiresAt: '2027-01-10T00:00:00Z' });
    const page = await open({ resend: vi.fn(async () => ({ ok: true as const, data: renewed })) });
    await page.resend();
    expect(page.invitation()).toEqual(renewed);
    expect(page.message()?.key).toBe('invitations.detail.resent');
  });

  it('revokes only after confirming', async () => {
    const revoke = vi.fn(async () => ({ ok: true as const, data: undefined }));
    const cancelled = await open({ revoke }, false);
    await cancelled.revoke();
    expect(revoke).not.toHaveBeenCalled();

    TestBed.resetTestingModule();
    const page = await open({ revoke });
    await page.revoke();
    expect(revoke).toHaveBeenCalledWith('i1');
    expect(page.invitation()?.status).toBe('revoked');
  });

  it('reports a conflict on 409', async () => {
    const page = await open({
      resend: vi.fn(async () => ({ ok: false as const, status: 409, errors: {} })),
    });
    await page.resend();
    expect(page.message()?.key).toBe('invitations.detail.conflict');
  });
});

describe('InvitationFormPage', () => {
  it('preselects the only unit and opens the new invitation', async () => {
    const create = vi.fn(async () => ({ ok: true as const, data: invitation({ id: 'new' }) }));
    setup({
      activeUnits: vi.fn(async () => ({
        ok: true as const,
        data: [{ id: 'u1', name: 'Centro' }] as never,
      })),
      create,
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const page = build(InvitationFormPage);
    await page.ngOnInit();
    expect(page.form.controls.unitId.value).toBe('u1');
    page.form.patchValue({ email: 'joana@example.com', role: 'clinician' });
    await page.save();
    expect(create).toHaveBeenCalledWith('joana@example.com', 'clinician', 'u1');
    expect(navigate).toHaveBeenCalledWith(['/app/convites', 'new'], { state: { created: true } });
  });

  it('explains a duplicate on 409', async () => {
    setup({
      activeUnits: vi.fn(async () => ({ ok: true as const, data: [] })),
      create: vi.fn(async () => ({ ok: false as const, status: 409, errors: {} })),
    });
    const page = build(InvitationFormPage);
    page.form.setValue({ email: 'a@b.com', role: 'admin', unitId: 'u1' });
    await page.save();
    expect(page.errorKey()).toBe('invitations.form.duplicate');
  });
});
