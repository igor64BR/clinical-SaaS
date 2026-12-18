import {
  LucideCircleAlert,
  LucideIcon,
  LucideInbox,
  LucideSearchX,
  LucideTriangleAlert,
} from '@lucide/angular';

/**
 * Only the icons used by the app are imported here, so the rest of Lucide is tree-shaken.
 * Add an entry when a screen needs a new icon.
 */
export const ICONS = {
  inbox: LucideInbox,
  'search-x': LucideSearchX,
  'circle-alert': LucideCircleAlert,
  'triangle-alert': LucideTriangleAlert,
} as const satisfies Record<string, LucideIcon>;

export type IconName = keyof typeof ICONS;
