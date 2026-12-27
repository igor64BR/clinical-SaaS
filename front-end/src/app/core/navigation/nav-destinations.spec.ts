import { context } from '../../../testing/msw/fixtures';
import {
  homeDestinationFor,
  homePathFor,
  layoutFor,
  MAX_TABS,
  NAV_DESTINATIONS,
} from './nav-destinations';

const ids = (list: readonly { id: string }[]) => list.map((d) => d.id);

describe('layoutFor', () => {
  it('returns nothing without a context', () => {
    expect(layoutFor(null).all).toEqual([]);
  });

  it('never lists a destination that has no real screen yet', () => {
    const unbuilt = NAV_DESTINATIONS.filter((d) => !d.built).map((d) => d.id);
    for (const ctx of [
      context(),
      context({ roles: ['secretary'], permissions: [] }),
      context({ roles: ['clinician', 'admin'] }),
      context({ accountKind: 'patient', roles: [], permissions: [] }),
      context({ accountKind: 'platform', roles: [], permissions: [] }),
    ]) {
      const layout = layoutFor(ctx);
      expect(ids(layout.all).filter((id) => unbuilt.includes(id))).toEqual([]);
    }
  });

  it('patient sees Agendar, Consultas and Perfil', () => {
    const layout = layoutFor(context({ accountKind: 'patient', roles: [], permissions: [] }));
    expect(ids(layout.all)).toEqual(['agendar', 'minhas-consultas', 'perfil']);
  });

  it('puts Pedidos LGPD under "Mais", never in the tab bar, for secretary and admin only', () => {
    for (const roles of [['secretary'], ['admin']]) {
      const layout = layoutFor(
        context({ roles, permissions: ['patients.read', 'privacy-requests.manage'] }),
      );
      expect(ids(layout.tabs)).not.toContain('pedidos-lgpd');
      expect(ids(layout.more)).toContain('pedidos-lgpd');
    }
    const clinician = layoutFor(context({ roles: ['clinician'], permissions: ['patients.read'] }));
    expect(ids(clinician.all)).not.toContain('pedidos-lgpd');
    const withoutPermission = layoutFor(context({ roles: ['secretary'], permissions: [] }));
    expect(ids(withoutPermission.all)).not.toContain('pedidos-lgpd');
  });

  it('secretary never sees Unidades or clinical-only destinations', () => {
    const layout = layoutFor(context({ roles: ['secretary'], permissions: [] }));
    expect(ids(layout.all)).not.toContain('unidades');
    expect(ids(layout.all)).not.toContain('procedimentos');
  });

  it('admin sees Unidades only through the units.manage permission, as a tab without "Mais"', () => {
    const layout = layoutFor(context());
    expect(ids(layout.tabs)).toEqual(['unidades']);
    expect(layout.more).toEqual([]);
    expect(ids(layoutFor(context({ permissions: [] })).all)).not.toContain('unidades');
  });

  it('admin + clinician gets no duplicates and never more than the tab limit', () => {
    const layout = layoutFor(context({ roles: ['clinician', 'admin'] }));
    expect(layout.tabs.length).toBeLessThanOrEqual(MAX_TABS);
    expect(new Set(ids(layout.all)).size).toBe(layout.all.length);
  });
});

describe('Indicadores destination', () => {
  const withRead = (roles: string[]) => context({ roles, permissions: ['indicators.read'] });

  it('shows one Indicadores item to secretary, clinician and admin with indicators.read', () => {
    for (const roles of [['secretary'], ['clinician'], ['admin'], ['clinician', 'admin']]) {
      const all = ids(layoutFor(withRead(roles)).all);
      expect(all.filter((id) => id === 'indicadores')).toHaveLength(1);
    }
    expect(ids(layoutFor(context({ roles: ['admin'], permissions: [] })).all)).not.toContain(
      'indicadores',
    );
  });

  it('is the admin tab and the admin home; old destinations are gone', () => {
    expect(ids(layoutFor(withRead(['admin'])).tabs)).toContain('indicadores');
    expect(homePathFor(withRead(['admin']))).toBe('indicadores');
    const old = ['painel', 'indicadores-operacionais', 'meus-indicadores'];
    expect(NAV_DESTINATIONS.filter((d) => old.includes(d.id))).toEqual([]);
  });
});

describe('Pacientes destination', () => {
  it('shows only with patients.read', () => {
    const withRead = context({ roles: ['secretary'], permissions: ['patients.read'] });
    const without = context({ roles: ['secretary'], permissions: [] });
    expect(ids(layoutFor(withRead).all)).toContain('pacientes');
    expect(ids(layoutFor(without).all)).not.toContain('pacientes');
  });
});

describe('homePathFor', () => {
  it('opens the neutral home for profiles without a built destination', () => {
    expect(homePathFor(context({ roles: ['secretary'], permissions: [] }))).toBe('inicio');
  });

  it('opens Agendar for the patient account', () => {
    expect(homePathFor(context({ accountKind: 'patient', roles: [], permissions: [] }))).toBe(
      'agendar',
    );
  });

  it('sends the secretary to Pacientes', () => {
    expect(homePathFor(context({ roles: ['secretary'], permissions: ['patients.read'] }))).toBe(
      'pacientes',
    );
  });

  it('falls back to the neutral home while the role home is not built', () => {
    expect(homePathFor(context({ roles: ['clinician'], permissions: ['patients.read'] }))).toBe(
      'inicio',
    );
    expect(
      homePathFor(context({ roles: ['admin'], permissions: ['patients.read', 'units.manage'] })),
    ).toBe('inicio');
  });

  it('picks the role home by precedence clinician > admin > secretary', () => {
    expect(homeDestinationFor(context({ roles: ['secretary', 'clinician', 'admin'] }))).toBe(
      'agenda',
    );
    expect(homeDestinationFor(context({ roles: ['secretary', 'admin'] }))).toBe('indicadores');
    expect(homeDestinationFor(context({ roles: ['secretary'] }))).toBe('pacientes');
    expect(homeDestinationFor(context({ accountKind: 'patient', roles: [] }))).toBeNull();
  });
});

describe('agenda destinations', () => {
  const team = (roles: string[]) =>
    context({ roles, permissions: ['scheduling.read', 'patients.read'] });

  it('clinician sees Agenda and Minha agenda', () => {
    const all = ids(layoutFor(team(['clinician'])).all);
    expect(all).toContain('agenda');
    expect(all).toContain('minha-agenda');
  });

  it('secretary sees Agenda but never Minha agenda', () => {
    const all = ids(layoutFor(team(['secretary'])).all);
    expect(all).toContain('agenda');
    expect(all).not.toContain('minha-agenda');
  });

  it('hides both without scheduling.read', () => {
    const all = ids(layoutFor(context({ roles: ['clinician'], permissions: [] })).all);
    expect(all).not.toContain('agenda');
    expect(all).not.toContain('minha-agenda');
  });
});

describe('Financeiro destination', () => {
  it('shows only with payments.read, never for the clinician', () => {
    const secretary = context({ roles: ['secretary'], permissions: ['payments.read'] });
    const clinician = context({ roles: ['clinician'], permissions: ['scheduling.read'] });
    expect(ids(layoutFor(secretary).all)).toContain('financeiro');
    expect(ids(layoutFor(clinician).all)).not.toContain('financeiro');
  });
});

describe('platform destinations', () => {
  const platform = (permissions: string[]) =>
    context({
      accountKind: 'platform',
      roles: [],
      organization: null,
      activeUnit: null,
      units: [],
      permissions,
    });
  // The API sends no permission for a platform account: the account kind is what counts.
  const all: string[] = [];

  it('shows Organizacoes, Painel and Auditoria as the three tabs, in that order, without "Mais"', () => {
    const layout = layoutFor(platform(all));
    expect(ids(layout.tabs)).toEqual(['organizacoes', 'plataforma', 'auditoria-plataforma']);
    expect(layout.more).toEqual([]);
  });

  it('lands on the Painel', () => {
    expect(homePathFor(platform(all))).toBe('plataforma');
  });

  it('never shows team destinations to a platform account', () => {
    const visible = ids(layoutFor(platform([...all, 'scheduling.read', 'units.manage'])).all);
    expect(visible).toEqual(['organizacoes', 'plataforma', 'auditoria-plataforma']);
  });

  it('never shows platform destinations to team or patient accounts, even with the permission', () => {
    const granted = ['platform.organizations.read', 'platform.audit.read'];
    for (const ctx of [
      context({ permissions: granted }),
      context({ roles: ['secretary'], permissions: granted }),
      context({ accountKind: 'patient', roles: [], permissions: granted }),
    ]) {
      const visible = ids(layoutFor(ctx).all);
      expect(visible).not.toContain('organizacoes');
      expect(visible).not.toContain('plataforma');
      expect(visible).not.toContain('auditoria-plataforma');
    }
  });
});
