import type { IconName } from '../../ui/icon/icons';
import type { MeContextResponse } from '../../api/generated/types.gen';

/** Profile that drives tab order (docs/ux/arquitetura-informacao.md). Team roles come from /me/context.roles. */
export type NavProfile = 'patient' | 'platform' | 'secretary' | 'clinician' | 'admin';

export interface NavDestination {
  readonly id: string;
  /** Path under /app. */
  readonly path: string;
  /** i18n key of the label. */
  readonly label: string;
  readonly icon: IconName;
  /**
   * Real back-end permission. When set, it alone decides visibility.
   * Without it the destination is a placeholder shown by profile (no data behind it yet).
   */
  readonly permission?: string;
  readonly profiles: readonly NavProfile[];
  /** With `permission`: the profile list also has to match (Minha agenda is clinician only). */
  readonly profileGated?: boolean;
  /** Never a tab: lives under "Mais" (needs a "Mais" entry even when the bar has room). */
  readonly moreOnly?: boolean;
  /** False while the module change has not shipped: route shows the "em construcao" page. */
  readonly built: boolean;
}

const d = (
  id: string,
  icon: IconName,
  profiles: NavProfile[],
  extra: Partial<Pick<NavDestination, 'permission' | 'built' | 'profileGated' | 'moreOnly'>> = {},
): NavDestination => ({
  id,
  path: id,
  label: `nav.${id}`,
  icon,
  profiles,
  built: false,
  ...extra,
});

export const NAV_DESTINATIONS: readonly NavDestination[] = [
  d('agendar', 'calendar-days', ['patient'], { built: true }),
  d('minhas-consultas', 'list', ['patient'], { built: true }),
  d('perfil', 'user', ['patient'], { built: true }),
  d('minha-agenda', 'calendar-check', ['clinician'], {
    permission: 'scheduling.read',
    profileGated: true,
    built: true,
  }),
  d('agenda', 'calendar', ['secretary', 'clinician', 'admin'], {
    permission: 'scheduling.read',
    built: true,
  }),
  d('pacientes', 'users', ['secretary', 'clinician', 'admin'], {
    permission: 'patients.read',
    built: true,
  }),
  d('servicos', 'tags', ['secretary', 'clinician', 'admin']),
  d('financeiro', 'wallet', ['secretary', 'admin'], { permission: 'payments.read', built: true }),
  d('painel', 'chart-column', ['admin']),
  d('indicadores-operacionais', 'chart-column', ['secretary']),
  d('meus-indicadores', 'chart-column', ['clinician']),
  d('meu-perfil', 'id-card', ['clinician']),
  d('orcamentos', 'file-text', ['secretary']),
  d('bloqueios', 'ban', ['secretary', 'admin']),
  d('expediente', 'clock', ['secretary', 'clinician', 'admin']),
  d('calendario-externo', 'refresh-cw', ['secretary', 'clinician', 'admin']),
  d('procedimentos', 'stethoscope', ['clinician', 'admin']),
  d('unidades', 'building-2', ['admin'], { permission: 'units.manage', built: true }),
  d('equipe', 'users-round', ['admin'], {
    permission: 'professional-registries.manage',
    built: true,
    moreOnly: true,
  }),
  d('convites', 'mail', ['admin'], {
    permission: 'invitations.manage',
    built: true,
    moreOnly: true,
  }),
  d('recebimento', 'credit-card', ['admin']),
  d('pagina-publica', 'qr-code', ['admin']),
  d('pedidos-lgpd', 'shield-check', ['secretary', 'admin'], {
    permission: 'privacy-requests.manage',
    built: true,
    moreOnly: true,
  }),
  d('auditoria', 'shield-check', ['admin']),
  d('conciliacao', 'git-compare', ['admin']),
  // /me/context does not list platform permissions (only the account kind), so the profile decides.
  d('organizacoes', 'building-2', ['platform'], { built: true }),
  d('plataforma', 'gauge', ['platform'], { built: true }),
  d('auditoria-plataforma', 'shield-check', ['platform'], { built: true }),
];

/** Mobile tab order per profile. Anything visible and not listed goes to "Mais". */
const TABS: Record<string, readonly string[]> = {
  patient: ['agendar', 'minhas-consultas', 'perfil'],
  platform: ['organizacoes', 'plataforma', 'auditoria-plataforma'],
  secretary: ['agenda', 'pacientes', 'servicos', 'financeiro'],
  clinician: ['minha-agenda', 'agenda', 'pacientes'],
  admin: ['agenda', 'pacientes', 'servicos', 'painel'],
  'admin+clinician': ['minha-agenda', 'agenda', 'pacientes', 'painel'],
};

const ROLE_PROFILES: Record<string, NavProfile> = {
  secretary: 'secretary',
  clinician: 'clinician',
  admin: 'admin',
};

export const MAX_TABS = 4;

export function profilesOf(context: MeContextResponse | null): NavProfile[] {
  if (!context) return [];
  if (context.accountKind === 'patient') return ['patient'];
  if (context.accountKind === 'platform') return ['platform'];
  return context.roles.map((role) => ROLE_PROFILES[role]).filter((p): p is NavProfile => !!p);
}

export function isVisible(destination: NavDestination, context: MeContextResponse | null): boolean {
  if (!context) return false;
  const profiles = profilesOf(context);
  // A platform account sees platform destinations only, whatever permissions it carries.
  if (profiles.includes('platform') && !destination.profiles.includes('platform')) return false;
  if (destination.permission) {
    const allowed = context.permissions.includes(destination.permission);
    return (
      allowed &&
      (!destination.profileGated || destination.profiles.some((p) => profiles.includes(p)))
    );
  }
  return destination.profiles.some((p) => profiles.includes(p));
}

export interface NavLayout {
  /** Every visible destination, tab order first (desktop menu). */
  readonly all: readonly NavDestination[];
  /** Up to MAX_TABS destinations for the mobile tab bar. */
  readonly tabs: readonly NavDestination[];
  /** Overflow shown under "Mais". Empty means no "Mais" tab. */
  readonly more: readonly NavDestination[];
}

function tabOrder(profiles: NavProfile[]): readonly string[] {
  const key = [...new Set(profiles)].sort().join('+');
  if (TABS[key]) return TABS[key];
  const merged: string[] = [];
  const lists = profiles.map((p) => TABS[p] ?? []);
  for (let i = 0; i < MAX_TABS; i++) {
    for (const list of lists) {
      if (list[i] && !merged.includes(list[i])) merged.push(list[i]);
    }
  }
  return merged;
}

export function layoutFor(context: MeContextResponse | null): NavLayout {
  // A destination without a real screen never shows up (app-shell spec): no link to a placeholder.
  const visible = NAV_DESTINATIONS.filter((dest) => dest.built && isVisible(dest, context));
  const order = tabOrder(profilesOf(context));
  const ordered = [
    ...order
      .map((id) => visible.find((dest) => dest.id === id))
      .filter((dest): dest is NavDestination => !!dest),
    ...visible.filter((dest) => !order.includes(dest.id)),
  ];
  // Everything fits in the bar: no "Mais". Otherwise MAX_TABS tabs and the rest under "Mais".
  const pinned = ordered.filter((dest) => !dest.moreOnly);
  const fits = ordered.length <= MAX_TABS + 1 && pinned.length === ordered.length;
  const tabs = fits ? ordered : pinned.slice(0, MAX_TABS);
  const more = ordered.filter((dest) => !tabs.includes(dest));
  return { all: [...tabs, ...more], tabs, more };
}

export function findDestination(id: string): NavDestination | undefined {
  return NAV_DESTINATIONS.find((dest) => dest.id === id);
}

/** Neutral landing screen: no permission needed, used when no built destination is allowed. */
export const HOME_PATH = 'inicio';

/** Role landing page (Gate 2): clinician > admin > secretary. Platform admin lands on the Painel. Null for patient. */
const ROLE_HOMES: readonly (readonly [NavProfile, string])[] = [
  ['platform', 'plataforma'],
  ['clinician', 'agenda'],
  ['admin', 'painel'],
  ['secretary', 'pacientes'],
];

export function homeDestinationFor(context: MeContextResponse | null): string | null {
  const profiles = profilesOf(context);
  return ROLE_HOMES.find(([profile]) => profiles.includes(profile))?.[1] ?? null;
}

/**
 * Team: role landing page when built and allowed, otherwise the neutral home.
 * Patient / platform: first built destination, otherwise the neutral home.
 */
export function homePathFor(context: MeContextResponse | null): string {
  const roleHome = homeDestinationFor(context);
  if (roleHome) {
    const dest = findDestination(roleHome);
    return dest?.built && isVisible(dest, context) ? dest.path : HOME_PATH;
  }
  return layoutFor(context).all[0]?.path ?? HOME_PATH;
}
