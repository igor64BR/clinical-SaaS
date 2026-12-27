import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { registryMember } from '../../../testing/msw/team';
import type { ProfessionalRegistryMemberResponse } from '../../api/generated/types.gen';
import { translocoTesting } from '../../i18n/testing';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { TeamMemberPage } from './team-member.page';
import { TeamService } from './team.service';

const ok = (data: ProfessionalRegistryMemberResponse) => ({ ok: true as const, data });

async function mount(member: ProfessionalRegistryMemberResponse, team: Partial<TeamService> = {}) {
  const confirm = vi.fn(async () => true);
  TestBed.configureTestingModule({
    imports: [TeamMemberPage, translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: TeamService, useValue: { get: async () => ok(member), ...team } },
      { provide: ConfirmDialogService, useValue: { confirm } },
    ],
  });
  const fixture = TestBed.createComponent(TeamMemberPage);
  fixture.componentRef.setInput('userId', member.userId);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  const settle = async () => {
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
  };
  return { el: fixture.nativeElement as HTMLElement, confirm, settle };
}

const button = (el: HTMLElement, text: string) =>
  [...el.querySelectorAll('ion-button')].find((b) => b.textContent?.includes(text)) as HTMLElement;

describe('TeamMemberPage', () => {
  it('validates a pending registry and shows it active', async () => {
    const validate = vi.fn(async () => ok(registryMember({ status: 'active' })));
    const { el, settle } = await mount(registryMember(), { validate });
    expect(el.textContent).toContain('Pendente');
    button(el, 'Validar').click();
    await settle();
    expect(validate).toHaveBeenCalledWith('u-1');
    expect(el.textContent).toContain('Registro validado.');
    expect(el.textContent).toContain('Ativo');
    expect(button(el, 'Validar')).toBeUndefined();
  });

  it('asks for confirmation before inactivating and does nothing when cancelled', async () => {
    const inactivate = vi.fn(async () => ok(registryMember({ status: 'inactive' })));
    const { el, confirm, settle } = await mount(registryMember({ status: 'active' }), {
      inactivate,
    });
    confirm.mockResolvedValueOnce(false);
    button(el, 'Inativar').click();
    await settle();
    expect(inactivate).not.toHaveBeenCalled();

    button(el, 'Inativar').click();
    await settle();
    expect(confirm).toHaveBeenCalledTimes(2);
    expect(inactivate).toHaveBeenCalledWith('u-1');
    expect(el.textContent).toContain('Registro inativado.');
    expect(button(el, 'Inativar')).toBeUndefined();
  });

  it('does not offer validation while the form holds unsaved changes', async () => {
    const { el, settle } = await mount(registryMember());
    const input = el.querySelector('input') as HTMLInputElement;
    input.value = '999';
    input.dispatchEvent(new Event('input'));
    await settle();
    expect(button(el, 'Validar')).toBeUndefined();
  });

  it('saves the CRO and UF and keeps the registry pending', async () => {
    const save = vi.fn(async () => ok(registryMember({ number: '999', status: 'pending' })));
    const { el, settle } = await mount(registryMember({ status: 'active' }), { save });
    const input = el.querySelector('input') as HTMLInputElement;
    input.value = '999';
    input.dispatchEvent(new Event('input'));
    await settle();
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await settle();
    expect(save).toHaveBeenCalledWith('u-1', '999', 'ES');
    expect(el.textContent).toContain('Pendente');
  });

  it('shows not found when the member is not in the unit', async () => {
    const { el } = await mount(registryMember(), {
      get: async () => ({ ok: false as const, status: 404, errors: {} }),
    });
    expect(el.textContent).toContain('Não encontramos este membro');
  });
});
