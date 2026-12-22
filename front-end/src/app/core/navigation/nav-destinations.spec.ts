import { context } from '../../../testing/msw/fixtures';
import { homePathFor, layoutFor, MAX_TABS, NAV_DESTINATIONS } from './nav-destinations';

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

  it('patient and platform admin see no destination until their screens exist', () => {
    expect(layoutFor(context({ accountKind: 'patient', roles: [], permissions: [] })).all).toEqual(
      [],
    );
    expect(layoutFor(context({ accountKind: 'platform', roles: [], permissions: [] })).all).toEqual(
      [],
    );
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
    for (const ctx of [
      context({ accountKind: 'patient', roles: [], permissions: [] }),
      context({ accountKind: 'platform', roles: [], permissions: [] }),
      context({ roles: ['secretary'], permissions: [] }),
      context({ roles: ['clinician'], permissions: [] }),
    ]) {
      expect(homePathFor(ctx)).toBe('inicio');
    }
  });

  it('opens the first built destination when there is one', () => {
    expect(homePathFor(context())).toBe('unidades');
  });
});
