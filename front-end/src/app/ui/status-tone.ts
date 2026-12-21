import { IconName } from './icon/icons';

export type StatusTone = 'critical' | 'warning' | 'success' | 'info' | 'neutral';

export const STATUS_TONES: readonly StatusTone[] = [
  'critical',
  'warning',
  'success',
  'info',
  'neutral',
];

/** Icon per tone. Critical always shows its icon; others show it in banners. */
export const TONE_ICON: Record<StatusTone, IconName> = {
  critical: 'circle-alert',
  warning: 'triangle-alert',
  success: 'check',
  info: 'info',
  neutral: 'info',
};
