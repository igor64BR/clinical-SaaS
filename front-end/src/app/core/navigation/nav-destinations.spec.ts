import { context } from '../../../testing/msw/fixtures';
import { layoutFor, MAX_TABS } from './nav-destinations';

const ids = (list: readonly { id: string }[]) => list.map((d) => d.id);

describe('layoutFor', () => {
  it('returns nothing without a context', () => {
    expect(layoutFor(null).all).toEqual([]);
  });

  it('patient gets the four patient tabs and no "Mais"', () => {
    const layout = layoutFor(context({ accountKind: 'patient', roles: [], permissions: [] }));
    expect(ids(layout.tabs)).toEqual(['inicio', 'agendar', 'minhas-consultas', 'perfil']);
    expect(layout.more).toEqual([]);
  });

  it('platform admin sees only platform destinations', () => {
    const layout = layoutFor(context({ accountKind: 'platform', roles: [], permissions: [] }));
    expect(ids(layout.all)).toEqual(['organizacoes', 'plataforma', 'auditoria-plataforma']);
  });

  it('secretary never sees Unidades or clinical-only destinations', () => {
    const layout = layoutFor(context({ roles: ['secretary'], permissions: [] }));
    expect(ids(layout.tabs)).toEqual(['agenda', 'pacientes', 'servicos', 'caixa']);
    expect(ids(layout.all)).not.toContain('unidades');
    expect(ids(layout.all)).not.toContain('procedimentos');
  });

  it('admin sees Unidades only through the units.manage permission', () => {
    expect(ids(layoutFor(context()).more)).toContain('unidades');
    expect(ids(layoutFor(context({ permissions: [] })).all)).not.toContain('unidades');
  });

  it('admin + clinician gets the explicit union order', () => {
    const layout = layoutFor(context({ roles: ['clinician', 'admin'] }));
    expect(ids(layout.tabs)).toEqual(['minha-agenda', 'agenda', 'pacientes', 'painel']);
    expect(layout.tabs.length).toBeLessThanOrEqual(MAX_TABS);
    expect(new Set(ids(layout.all)).size).toBe(layout.all.length);
  });
});
