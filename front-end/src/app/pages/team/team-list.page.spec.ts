import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { registryMember } from '../../../testing/msw/team';
import { translocoTesting } from '../../i18n/testing';
import { TeamListPage } from './team-list.page';
import { TeamService } from './team.service';

async function mount(list: TeamService['list']) {
  TestBed.configureTestingModule({
    imports: [TeamListPage, translocoTesting()],
    providers: [provideRouter([]), { provide: TeamService, useValue: { list } }],
  });
  const fixture = TestBed.createComponent(TeamListPage);
  fixture.detectChanges();
  await fixture.whenStable();
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('TeamListPage', () => {
  it('lists clinicians as cards with name, role and the registry badge', async () => {
    const el = await mount(async () => ({
      ok: true as const,
      data: [
        registryMember({ status: 'active' }),
        registryMember({ userId: 'u-2', fullName: 'Dr. Rafael Lima', status: 'pending' }),
        registryMember({ userId: 'u-3', fullName: 'Dra. Helena Souza', status: 'inactive' }),
      ],
    }));
    const cards = [...el.querySelectorAll('app-team-member-card')].map((c) => c.textContent ?? '');
    expect(cards).toHaveLength(3);
    expect(cards[0]).toContain('Dra. Camila Rocha');
    expect(cards[0]).toContain('Clínico');
    expect(cards[0]).toContain('CRO-ES 12345');
    expect(cards[0]).toContain('Ativo');
    expect(cards[1]).toContain('Pendente');
    expect(cards[2]).toContain('Inativo');
  });

  it('shows the empty state and the no-permission state', async () => {
    expect((await mount(async () => ({ ok: true as const, data: [] }))).textContent).toContain(
      'Nenhum clínico nesta unidade',
    );
    TestBed.resetTestingModule();
    expect(
      (await mount(async () => ({ ok: false as const, status: 403, errors: {} }))).textContent,
    ).toContain('Sem acesso');
  });
});
