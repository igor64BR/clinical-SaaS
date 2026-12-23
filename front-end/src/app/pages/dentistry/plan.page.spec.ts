import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { PlanItemResponse, PlanResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { DentistryService } from './dentistry.service';
import { PlanPage } from './plan.page';

const ok = (data: unknown) => async () => ({ ok: true, data });
const fail = (status: number) => async () => ({ ok: false, status, errors: {} });
const summary = (over: object = {}) => ({
  id: 'pl-1',
  version: 1,
  status: 'draft',
  authorUserId: 'u-1',
  authorName: 'Dr. Ana',
  createdAt: '2026-03-05T13:00:00Z',
  basedOnId: null,
  revision: 3,
  itemCount: 2,
  total: 350,
  ...over,
});
const item = (over: Partial<PlanItemResponse>): PlanItemResponse => ({
  id: 'i-1',
  procedureId: 'proc-1',
  procedureCode: 'REST',
  procedureName: 'Restauração',
  tooth: 36,
  faces: ['O'],
  quantity: 1,
  unitPrice: 150,
  stage: 1,
  position: 1,
  status: 'pending',
  lineTotal: 150,
  ...over,
});
const detail = (over: object = {}): PlanResponse => ({
  plan: summary(over) as PlanResponse['plan'],
  items: [
    item({}),
    item({
      id: 'i-2',
      procedureName: 'Limpeza',
      tooth: null,
      unitPrice: 200,
      stage: 2,
      status: 'done',
    }),
  ],
});
const procedures = [
  {
    id: 'proc-1',
    code: 'REST',
    name: 'Restauração',
    defaultPrice: 150,
    serviceId: null,
    active: true,
  },
];

async function settle(fixture: { detectChanges(): void; whenStable(): Promise<unknown> }) {
  await new Promise((resolve) => setTimeout(resolve));
  await fixture.whenStable();
  fixture.detectChanges();
}

type Mocks = Partial<Record<keyof DentistryService, unknown>>;
async function mount(
  service: Mocks = {},
  permissions = ['dentistry.read', 'dentistry.write'],
  userId = 'u-1',
) {
  const unit = { id: 'unit-1', name: 'Centro', isActive: true };
  const calls = { replace: [] as unknown[][], activate: 0, create: [] as unknown[] };
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([{ path: '**', children: [] }]),
      {
        provide: SessionStore,
        useValue: {
          permissions: signal(new Set(permissions)),
          activeUnit: signal(unit),
          context: signal({ user: { id: userId }, units: [unit] }),
        },
      },
      {
        provide: DentistryService,
        useValue: {
          procedures: ok(procedures),
          plans: ok([summary()]),
          plan: ok(detail()),
          createPlan: async (...a: unknown[]) => (
            calls.create.push(a),
            { ok: true, data: detail() }
          ),
          replaceItems: async (...a: unknown[]) => (
            calls.replace.push(a),
            { ok: true, data: detail() }
          ),
          activate: async () => (
            calls.activate++,
            { ok: true, data: detail({ status: 'active' }) }
          ),
          ...service,
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(PlanPage);
  fixture.componentRef.setInput('id', 'p-1');
  fixture.detectChanges();
  await settle(fixture);
  const el = fixture.nativeElement as HTMLElement;
  const text = () => el.textContent ?? '';
  const button = (label: string) =>
    [...el.querySelectorAll('ion-button')].find((b) => b.textContent?.includes(label)) as
      | HTMLElement
      | undefined;
  return { fixture, el, text, calls, button };
}

describe('PlanPage', () => {
  it('shows versions, items by stage, done marker and total in BRL', async () => {
    const { text } = await mount();
    const t = text().replace(/\s/g, ' ');
    expect(t).toContain('Versão 1');
    expect(t).toContain('Etapa 1');
    expect(t).toContain('Etapa 2');
    expect(t).toContain('Realizado');
    expect(t).toContain('R$ 350,00');
  });

  it('lets the author save with the revision and activate', async () => {
    const { fixture, button, calls } = await mount();
    expect(button('Ativar plano')).toBeTruthy();
    button('Remover')!.click();
    await settle(fixture);
    button('Salvar itens')!.click();
    await settle(fixture);
    expect(calls.replace[0].slice(0, 3)).toEqual(['p-1', 'pl-1', 3]);
    expect((calls.replace[0][3] as unknown[]).length).toBe(1);
    button('Ativar plano')!.click();
    await settle(fixture);
    expect(calls.activate).toBe(1);
  });

  it('asks to reload on a stale revision and keeps nothing silently', async () => {
    const { fixture, button, text } = await mount({ replaceItems: fail(409) });
    button('Remover')!.click();
    await settle(fixture);
    button('Salvar itens')!.click();
    await settle(fixture);
    expect(text()).toContain('O rascunho mudou desde que você abriu');
    expect(button('Recarregar')).toBeTruthy();
  });

  it('shows another clinician draft read-only', async () => {
    const { text, button } = await mount({}, undefined, 'u-2');
    expect(text()).toContain('Rascunho de Dr. Ana');
    expect(button('Ativar plano')).toBeUndefined();
    expect(button('Salvar itens')).toBeUndefined();
    expect(button('Criar nova versão')).toBeUndefined();
  });

  it('offers a new version based on the selected one once no draft is open', async () => {
    const active = summary({ status: 'active' });
    const { fixture, button, calls } = await mount(
      { plans: ok([active]), plan: ok(detail({ status: 'active' })) },
      undefined,
      'u-2',
    );
    button('Criar nova versão')!.click();
    await settle(fixture);
    expect(calls.create).toEqual([['p-1', 'pl-1']]);
  });

  it('hides every action without dentistry.write', async () => {
    const { button } = await mount({ plans: ok([summary({ status: 'active' })]) }, [
      'dentistry.read',
    ]);
    expect(button('Criar nova versão')).toBeUndefined();
    expect(button('Ativar plano')).toBeUndefined();
  });

  it('offers to create the first draft when the patient has no plan', async () => {
    const { text, button } = await mount({ plans: ok([]) });
    expect(text()).toContain('ainda não tem plano');
    expect(button('Criar rascunho')).toBeTruthy();
  });

  it('shows no access on 403 without any plan data', async () => {
    const { text } = await mount({ plans: fail(403) });
    expect(text()).toContain('Você não tem acesso a este prontuário');
    expect(text()).not.toContain('Restauração');
  });

  it('shows a retry state on error', async () => {
    const { text } = await mount({ plans: fail(500) });
    expect(text()).toContain('Não foi possível carregar o plano');
  });

  it('adds an item from the catalog with its default price', async () => {
    const { fixture, el, button, calls } = await mount();
    const select = el.querySelector('select') as HTMLSelectElement;
    select.value = 'proc-1';
    select.dispatchEvent(new Event('change'));
    await settle(fixture);
    expect((el.querySelector('input[inputmode=decimal]') as HTMLInputElement).value).toBe('150');
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await settle(fixture);
    button('Salvar itens')!.click();
    await settle(fixture);
    expect((calls.replace[0][3] as unknown[]).length).toBe(3);
  });
});
